using System;
using System.Data;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithAuth.Modules.Users.Services;
using OrqelithCommon.Constants;
using OrqelithCommon.Contracts;
using OrqelithCommon.Dto;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Organizaciones.Services;

public sealed partial class OrganizacionesService
{
    private readonly AuthDbContext db;
    private readonly UserManager<Usuario> users;
    private readonly ISecurityEmailDelivery mail;
    private readonly ILogger<OrganizacionesService> logger;
    private readonly IConfiguration? configuration;
    public OrganizacionesService(AuthDbContext db, UserManager<Usuario> users, ISecurityEmailDelivery mail, ILogger<OrganizacionesService> logger, IConfiguration? configuration = null)
    {
        this.db = db;
        this.users = users;
        this.mail = mail;
        this.logger = logger;
        this.configuration = configuration;
    }
    private bool MailEnabled => configuration?.GetValue("Mail:SecurityFlowsEnabled", false) ?? false;
    private static bool Global(ClaimsPrincipal actor) => actor.IsInRole(global::OrqelithCommon.Constants.Roles.AdministradorGlobal);
    private static Guid? Context(ClaimsPrincipal actor) => Guid.TryParse(actor.FindFirst("org_id")?.Value, out var id) ? id : null;
    private static bool Mfa(ClaimsPrincipal actor) => actor.HasClaim("amr", "mfa"); // token ya validado por Auth
    private static void GlobalOnly(ClaimsPrincipal actor)
    {
        if (!Global(actor) || !Mfa(actor))
            throw new ForbiddenAppException("Acción reservada al Administrador Global con MFA.");
    }
    // Comprobación de membresía viva; no confiar en identificadores ni roles enviados por el cliente.
    private async Task<Organizacion> Access(Guid orgId, ClaimsPrincipal actor, bool write, CancellationToken ct)
    {
        if (!Global(actor) && Context(actor) != orgId)
            throw new NotFoundException("Organización no encontrada.");
        var org = await db.Organizaciones.SingleOrDefaultAsync(o => o.Id == orgId, ct) ?? throw new NotFoundException("Organización no encontrada.");
        if (Global(actor))
        {
            if (!Mfa(actor))
                throw new ForbiddenAppException("Activa MFA para administrar organizaciones.");
            return org;
        }
        var role = await db.Membresias.Where(m => m.OrganizacionId == orgId && m.UsuarioId == actor.RequiredUserId() && m.Activa)
            .Select(m => m.Rol).SingleOrDefaultAsync(ct);
        if (!org.Activa || role is not (global::OrqelithCommon.Constants.Roles.AdministradorEmpresa or global::OrqelithCommon.Constants.Roles.Operador or global::OrqelithCommon.Constants.Roles.Consulta))
            throw new NotFoundException("Organización no disponible.");
        if (write && role != global::OrqelithCommon.Constants.Roles.AdministradorEmpresa)
            throw new ForbiddenAppException("No autorizado para modificar la organización.");
        return org;
    }
    public async Task AuthorizeAudit(Guid orgId, ClaimsPrincipal actor, CancellationToken ct)
    {
        GlobalOnly(actor);
        await Access(orgId, actor, true, ct);
    }

    public async Task<OrganizacionDetalleDto> Detail(Guid orgId, ClaimsPrincipal actor, CancellationToken ct)
    {
        var org = await Access(orgId, actor, false, ct);
        var edit = Global(actor) || actor.IsInRole(global::OrqelithCommon.Constants.Roles.AdministradorEmpresa);
        var available = Global(actor) ? 0 : await db.Membresias.CountAsync(m => m.UsuarioId == actor.RequiredUserId() && m.Activa && m.Organizacion.Activa, ct);
        return new OrganizacionDetalleDto(edit ? OrganizacionDatos.Administrative(org) : OrganizacionDatos.Public(org), edit, available);
    }
    public async Task<OrganizacionPaginaDto> List(OrganizacionesListRequestDto request, ClaimsPrincipal actor, CancellationToken ct)
    {
        GlobalOnly(actor);
        var (campo, asc) = ListRules.Validate(request, "nombre", "nombre", "creadaUtc", "activa", "nit", "ciudad", "actualizadaUtc", "usuarios");
        var search = ListRules.Text(request.Busqueda ?? request.Nombre, 250);
        var pais = ListRules.Text(request.Pais, 2);
        var ciudad = ListRules.Text(request.Ciudad, 100);
        var moneda = ListRules.Text(request.Moneda, 3);
        var tipo = ListRules.Text(request.TipoIdentificacion, 20);
        var ids = request.Ids;
        if (ids is not null && (ids.Length is < 1 or > PageBounds.MaximumSize || ids.Contains(Guid.Empty) || ids.Distinct().Count() != ids.Length))
            throw new BusinessException("Selecciona entre 1 y 100 organizaciones distintas.");
        var all = db.Organizaciones.AsNoTracking();
        var query = all;
        if (ids is not null)
            query = query.Where(o => ids.Contains(o.Id));
        if (search is not null)
        {
            var nit = System.Text.RegularExpressions.Regex.Replace(search, @"[\s.\-]", "");
            query = query.Where(o => o.Nombre.Contains(search) || (o.RazonSocial != null && o.RazonSocial.Contains(search)) ||
                (o.NombreComercial != null && o.NombreComercial.Contains(search)) || (o.CorreoCorporativo != null && o.CorreoCorporativo.Contains(search)) ||
                (nit != "" && o.NumeroIdentificacion != null && o.NumeroIdentificacion.Contains(nit)));
        }
        if (request.Activa.HasValue)
            query = query.Where(o => o.Activa == request.Activa.Value);
        if (pais != null)
            query = query.Where(o => o.Pais == pais);
        if (ciudad != null)
            query = query.Where(o => o.Ciudad == ciudad);
        if (moneda != null)
            query = query.Where(o => o.Moneda == moneda);
        if (tipo != null)
            query = query.Where(o => o.TipoIdentificacion == tipo);
        var count = await query.CountAsync(ct);
        var ordered = campo switch
        {
            "creadautc" => asc ? query.OrderBy(o => o.CreadaUtc) : query.OrderByDescending(o => o.CreadaUtc),
            "actualizadautc" => asc ? query.OrderBy(o => o.ActualizadaUtc) : query.OrderByDescending(o => o.ActualizadaUtc),
            "activa" => asc ? query.OrderBy(o => o.Activa) : query.OrderByDescending(o => o.Activa),
            "nit" => asc ? query.OrderBy(o => o.NumeroIdentificacion) : query.OrderByDescending(o => o.NumeroIdentificacion),
            "ciudad" => asc ? query.OrderBy(o => o.Ciudad) : query.OrderByDescending(o => o.Ciudad),
            "usuarios" => asc ? query.OrderBy(o => db.Membresias.Count(m => m.OrganizacionId == o.Id && m.Activa)) : query.OrderByDescending(o => db.Membresias.Count(m => m.OrganizacionId == o.Id && m.Activa)),
            _ => asc ? query.OrderBy(o => o.Nombre) : query.OrderByDescending(o => o.Nombre)
        };
        var result = await ordered.ThenBy(o => o.Id).Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina)
            .Select(o => new OrganizacionItem(o.Id, o.Nombre, o.Activa, o.RazonSocial, o.NumeroIdentificacion,
                o.CorreoCorporativo, o.Ciudad, o.Pais, o.Moneda, o.CreadaUtc, o.ActualizadaUtc,
                db.Membresias.Count(m => m.OrganizacionId == o.Id && m.Activa), o.RowVersion)).ToListAsync(ct);
        var total = await all.CountAsync(ct);
        var activas = await all.CountAsync(o => o.Activa, ct);
        return new OrganizacionPaginaDto(request.Pagina, request.TamanoPagina, count, count == 0 ? 0 : (count - 1) / request.TamanoPagina + 1, result, new OrganizacionResumenDto(total, activas, total - activas));
    }
    private async Task Save(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Los datos cambiaron. Actualiza la información e inténtalo nuevamente.");
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException s && (s.Number == 2601 || s.Number == 2627))
        {
            throw new ConflictException("Existe un registro con la misma identificación o asociación.");
        }
    }
    private void Version(Organizacion org, string expected)
    {
        byte[] version;
        try
        {
            version = Convert.FromBase64String(expected);
        }
        catch (FormatException)
        {
            throw new BusinessException("Versión de registro inválida.");
        }
        if (version.Length != 8)
            throw new BusinessException("Versión de registro inválida.");
        if (!version.SequenceEqual(org.RowVersion))
            throw new ConflictException("Los datos cambiaron. Actualiza la información.");
        db.Entry(org).Property(o => o.RowVersion).OriginalValue = version;
    }
    private async Task Unique(Organizacion org, CancellationToken ct)
    {
        if (org.NumeroIdentificacion != null && await db.Organizaciones.AnyAsync(o => o.Id != org.Id && o.Pais == org.Pais &&
            o.TipoIdentificacion == org.TipoIdentificacion && o.NumeroIdentificacion == org.NumeroIdentificacion, ct))
            throw new ConflictException("Ya existe una organización con esa identificación.");
    }
    private void Audit(ClaimsPrincipal actor, Guid? org, string entity, Guid entityId, string action, object? before,
        object after, string trace, string? motivo = null)
    {
        static string Snapshot(object value)
        {
            var node = JsonSerializer.SerializeToNode(value)!.AsObject();
            node.Remove("RowVersion");
            return node.ToJsonString();
        }
        var oldJson = before is null ? null : Snapshot(before);
        var newJson = Snapshot(after);
        db.EventosAuditoria.Add(new AuditEvent
        {
            ActorId = actor.RequiredUserId(),
            OrganizacionId = org,
            Accion = action,
            Referencia = entityId.ToString(),
            Entidad = entity,
            EntidadId = entityId.ToString(),
            ValoresAnteriores = oldJson,
            ValoresNuevos = newJson,
            CamposModificados = OrganizacionDatos.Changed(oldJson, newJson),
            TransactionId = trace,
            Motivo = motivo
        });
    }
    private async Task<(Usuario User, bool Created)> Provision(AltaUsuarioOrganizacionDto dto)
    {
        var validation = new System.Collections.Generic.List<System.ComponentModel.DataAnnotations.ValidationResult>();
        if (!System.ComponentModel.DataAnnotations.Validator.TryValidateObject(dto, new System.ComponentModel.DataAnnotations.ValidationContext(dto), validation, true))
            throw new BusinessException(string.Join(" | ", validation.Select(x => x.ErrorMessage)));
        var email = dto.Email.Trim();
        var existing = await users.FindByEmailAsync(email);
        if (existing != null)
        {
            if (!dto.VincularExistente)
                throw new ConflictException("El correo ya existe. Confirma explícitamente la vinculación de la cuenta existente.");
            if (existing.CuentaPersonal || !existing.Activo || !existing.AccesoHabilitado || await users.IsInRoleAsync(existing, global::OrqelithCommon.Constants.Roles.AdministradorGlobal))
                throw new BusinessException("No se puede vincular esta cuenta.");
            if (!await db.Membresias.AnyAsync(m => m.UsuarioId == existing.Id))
                throw new BusinessException("La cuenta no tiene una membresía empresarial existente.");
            return (existing, false);
        }
        if (dto.VincularExistente)
            throw new BusinessException("La cuenta indicada no existe.");
        if (dto.DatosPersonales is not { } personal)
            throw new BusinessException("Datos personales obligatorios.");
        DatosPersonales.Validate(personal);
        await UniqueDocument(personal, null, CancellationToken.None);
        if (dto.EnviarInvitacion && !MailEnabled)
            throw new BusinessException("La activación por correo todavía no está disponible. Selecciona activación administrativa.");
        if (dto.Password is null && !dto.EnviarInvitacion)
            throw new BusinessException("Selecciona invitación o proporciona una contraseña.");
        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = email,
            UserName = email,
            NombreCompleto = personal.FullName(),
            Activo = true,
            LockoutEnabled = true,
            ActivacionAdministrativa = !dto.EnviarInvitacion,
            CambioContrasenaPendiente = dto.Password is not null
        };
        DatosPersonales.Apply(user, personal);
        IdentityResult created;
        try
        {
            created = dto.Password is null ? await users.CreateAsync(user) : await users.CreateAsync(user, dto.Password);
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException sql && sql.Number is 2601 or 2627)
        {
            throw new ConflictException("Ya existe una cuenta con ese correo o documento.");
        }
        if (!created.Succeeded)
            throw new BusinessException(string.Join(" | ", created.Errors.Select(e => e.Description)));
        // Roles operativos se obtienen de la membresía, jamás se otorgan globalmente.
        return (user, true);
    }
    private async Task UniqueDocument(DatosPersonalesDto dto, Guid? id, CancellationToken ct)
    {
        var number = DatosPersonalesDto.NormalizeDocument(dto.NumeroDocumento);
        if (await db.Users.AnyAsync(u => (!id.HasValue || u.Id != id.Value) && u.PaisDocumento == dto.PaisDocumento && u.TipoDocumento == dto.TipoDocumento && u.NumeroDocumento == number, ct))
            throw new ConflictException("Ya existe una cuenta con ese documento.");
    }
    private async Task<bool?> Invite(Usuario user, bool send)
    {
        if (!send)
            return null;
        if (!MailEnabled)
            return false;
        try
        {
            var confirmation = await users.GenerateEmailConfirmationTokenAsync(user);
            var reset = await users.GeneratePasswordResetTokenAsync(user);
            await mail.SendAsync(user.Email!, "Invitación a Orqelith", $"UsuarioId: {user.Id}\nConfirma tu correo usando el código: {confirmation}\nEstablece tu contraseña con el código de recuperación: {reset}\nEl código de confirmación vence en 24 horas; el de contraseña, en 30 minutos. No compartas estos códigos.");
            return true;
        }
        catch (Exception)
        {
            logger.LogWarning("Invitación no entregada; cuenta persistida. Usuario {UsuarioId}", user.Id);
            return false;
        }
    }
    private static string Perms(string role, string[]? requested, bool global)
    {
        if (role is not (global::OrqelithCommon.Constants.Roles.AdministradorEmpresa or global::OrqelithCommon.Constants.Roles.Operador or global::OrqelithCommon.Constants.Roles.Consulta) || (!global && role != global::OrqelithCommon.Constants.Roles.Operador))
            throw new BusinessException("Rol no autorizado.");
        var list = requested ?? Array.Empty<string>();
        if (role != global::OrqelithCommon.Constants.Roles.Operador && list.Length != 0 || list.Any(p => !Permissions.OperatorAllowlist.Contains(p, StringComparer.Ordinal)))
            throw new BusinessException("Permiso no autorizado.");
        return string.Join(',', list.Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal));
    }
    public async Task<AltaOrganizacionResultadoDto> Create(AltaOrganizacionDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        GlobalOnly(actor);
        ValidateNewAdministrators(dto.Administradores);
        OrganizacionDatos.ValidateCreation(dto.Datos);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var org = new Organizacion { Activa = dto.Activa };
        OrganizacionDatos.Apply(org, dto.Datos);
        await Unique(org, ct);
        if (!org.Activa)
        {
            org.DesactivadaUtc = DateTimeOffset.UtcNow;
            org.DesactivadaPor = actor.RequiredUserId();
            org.MotivoDesactivacion = "Creación inicialmente inactiva.";
        }
        var accounts = new System.Collections.Generic.List<(Usuario User, bool Invite)>();
        db.Organizaciones.Add(org);
        Audit(actor, org.Id, "Organizacion", org.Id, "ORGANIZACION_CREADA", null, OrganizacionDatos.Administrative(org), trace);
        foreach (var admin in dto.Administradores)
        {
            var (user, _) = await Provision(admin);
            accounts.Add((user, admin.EnviarInvitacion));
            if (!org.Activa)
                await SuspendNewAccount(user, org.Id, actor, trace, "Creación inicialmente inactiva.");
            db.Membresias.Add(new Membresia
            {
                OrganizacionId = org.Id,
                UsuarioId = user.Id,
                Rol = global::OrqelithCommon.Constants.Roles.AdministradorEmpresa,
                Activa = true
            });
            Audit(actor, org.Id, "Usuario", user.Id, "USUARIO_CREADO", null, new
            {
                user.Id,
                user.Email,
                user.NombreCompleto,
                PerfilPersonalRegistrado = true,
                user.ActivacionAdministrativa,
                user.CambioContrasenaPendiente
            }, trace);
            if (user.ActivacionAdministrativa)
                Audit(actor, org.Id, "Usuario", user.Id, "ACTIVACION_ADMINISTRATIVA", null, new
                {
                    user.CambioContrasenaPendiente,
                    user.EmailConfirmed
                }, trace);
            Audit(actor, org.Id, "Membresia", user.Id, "MEMBRESIA_CREADA", null, new
            {
                Rol = global::OrqelithCommon.Constants.Roles.AdministradorEmpresa,
                Activa = true
            }, trace);
        }
        await Save(ct);
        await tx.CommitAsync(ct);
        var results = new System.Collections.Generic.List<AdministradorCreadoDto>();
        foreach (var account in accounts)
            results.Add(new AdministradorCreadoDto(account.User.Id, await Invite(account.User, account.Invite)));
        bool? invitation = results.Any(r => r.InvitacionEnviada == false) ? false : results.Any(r => r.InvitacionEnviada == true) ? true : null;
        return new AltaOrganizacionResultadoDto(org.Id, org.Nombre, results, invitation);
    }
    public static void ValidateNewAdministrators(AltaUsuarioOrganizacionDto[]? admins)
    {
        if (admins is null || admins.Length is < 1 or > 50 || admins.Any(a => a is null || a.VincularExistente))
            throw new BusinessException("Registra entre 1 y 50 administradores nuevos. Las cuentas existentes se asignan desde Usuarios.");
        if (admins.Any(a => string.IsNullOrWhiteSpace(a.Email)) || admins.Select(a => a.Email.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != admins.Length)
            throw new BusinessException("Los correos de administradores deben ser únicos y obligatorios.");
    }
    public async Task<OrganizacionDetalleDto> Update(Guid id, ActualizarOrganizacionDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var org = await Access(id, actor, true, ct);
        Version(org, dto.RowVersion);
        var before = OrganizacionDatos.Administrative(org);
        OrganizacionDatos.Apply(org, dto.Datos);
        await Unique(org, ct);
        org.ActualizadaUtc = DateTimeOffset.UtcNow;
        Audit(actor, id, "Organizacion", id, "ORGANIZACION_ACTUALIZADA", before, OrganizacionDatos.Administrative(org), trace);
        await Save(ct);
        await tx.CommitAsync(ct);
        return new OrganizacionDetalleDto(OrganizacionDatos.Administrative(org), true);
    }
    public async Task<OrganizacionEstadoResultadoDto> State(Guid id, EstadoOrganizacionDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        var result = await BatchState(new(new[] { new OrganizacionSeleccionDto(id, dto.RowVersion) }, dto.Activa, dto.Motivo), actor, trace, ct);
        return new(result.Organizaciones.Single(), true, result.SesionesRevocadas);
    }
    public async Task<PagedResponseDto<MiembroItem>> Members(Guid org, MiembrosListRequestDto request, ClaimsPrincipal actor, CancellationToken ct)
    {
        await Access(org, actor, true, ct);
        var (sort, asc) = ListRules.Validate(request, "nombre", "nombre", "email", "rol", "activa");
        var text = ListRules.Text(request.Busqueda, 256);
        var role = ListRules.Text(request.Rol, 40);
        var query = db.Membresias.AsNoTracking().Where(m => m.OrganizacionId == org);
        if (text != null)
            query = query.Where(m => m.Usuario.NombreCompleto.Contains(text) || (m.Usuario.Email != null && m.Usuario.Email.Contains(text)));
        if (role != null)
            query = query.Where(m => m.Rol == role);
        if (request.Activa.HasValue)
            query = query.Where(m => (m.Activa && m.Organizacion.Activa) == request.Activa.Value);
        var total = await query.CountAsync(ct);
        var ordered = sort switch
        {
            "email" => asc ? query.OrderBy(m => m.Usuario.Email) : query.OrderByDescending(m => m.Usuario.Email),
            "rol" => asc ? query.OrderBy(m => m.Rol) : query.OrderByDescending(m => m.Rol),
            "activa" => asc ? query.OrderBy(m => m.Activa && m.Organizacion.Activa) : query.OrderByDescending(m => m.Activa && m.Organizacion.Activa),
            _ => asc ? query.OrderBy(m => m.Usuario.NombreCompleto) : query.OrderByDescending(m => m.Usuario.NombreCompleto)
        };
        var items = await ordered.ThenBy(m => m.UsuarioId).Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina)
            .Select(m => new MiembroItem(m.UsuarioId, m.Usuario.NombreCompleto, m.Usuario.Email, m.Rol, m.Permisos, m.Activa, m.Usuario.Activo, m.Usuario.EmailConfirmed, m.Organizacion.Activa, m.RowVersion)).ToListAsync(ct);
        return PagedResponseDto<MiembroItem>.Create(request.Pagina, request.TamanoPagina, total, items);
    }
    public async Task<AltaMiembroResultadoDto> AddMember(Guid org, AltaMiembroDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var entity = await Access(org, actor, true, ct);
        // Global can prepare a NEW administrator for an inactive organization, without granting access.
        // This is the recovery path for legacy organizations without any eligible administrator.
        if (!entity.Activa && (!Global(actor) || dto.Rol != global::OrqelithCommon.Constants.Roles.AdministradorEmpresa || dto.Usuario.VincularExistente))
            throw new BusinessException("Organización inactiva. Solo Global puede registrar un administrador nuevo para preparar su reactivación.");
        var permissions = Perms(dto.Rol, dto.Permisos, Global(actor));
        if (!Global(actor) && dto.Usuario.VincularExistente)
            throw new ForbiddenAppException("Usa la asignación autorizada de operadores desde Usuarios.");
        var (user, created) = await Provision(dto.Usuario);
        if (!entity.Activa)
            await SuspendNewAccount(user, org, actor, trace, "Preparación de reactivación empresarial.");
        if (await db.Membresias.AnyAsync(m => m.UsuarioId == user.Id && m.OrganizacionId == org, ct))
            throw new ConflictException("Ya existe una membresía. Edítala desde el listado.");
        db.Membresias.Add(new Membresia
        {
            OrganizacionId = org,
            UsuarioId = user.Id,
            Rol = dto.Rol,
            Permisos = permissions
        });
        Audit(actor, org, "Usuario", user.Id, created ? "USUARIO_CREADO" : "USUARIO_VINCULADO", null, new
        {
            user.Id,
            user.Email,
            user.NombreCompleto,
            PerfilPersonalRegistrado = user.NumeroDocumento != null,
            user.ActivacionAdministrativa,
            user.CambioContrasenaPendiente
        }, trace);
        if (created && user.ActivacionAdministrativa)
            Audit(actor, org, "Usuario", user.Id, "ACTIVACION_ADMINISTRATIVA", null, new
            {
                user.CambioContrasenaPendiente,
                user.EmailConfirmed
            }, trace);
        Audit(actor, org, "Membresia", user.Id, "MEMBRESIA_CREADA", null, new
        {
            Rol = dto.Rol,
            Permisos = permissions,
            Activa = true
        }, trace);
        await Save(ct);
        await Revoke(user.Id, ct);
        await tx.CommitAsync(ct);
        return new AltaMiembroResultadoDto(user.Id, await Invite(user, created && dto.Usuario.EnviarInvitacion));
    }
    public async Task ChangeMember(Guid org, Guid userId, CambiarMiembroDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await ChangeMemberCore(org, userId, dto, actor, trace, ct);
        await tx.CommitAsync(ct);
    }
    private async Task ChangeMemberCore(Guid org, Guid userId, CambiarMiembroDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct, string? reason = null)
    {
        var entity = await Access(org, actor, true, ct);
        if (!entity.Activa)
            throw new BusinessException("Organización inactiva.");
        if (actor.RequiredUserId() == userId)
            throw new BusinessException("No puedes modificar tu propia membresía.");
        var m = await db.Membresias.Include(x => x.Usuario).SingleOrDefaultAsync(x => x.OrganizacionId == org && x.UsuarioId == userId, ct) ?? throw new NotFoundException("Membresía no encontrada.");
        if (await users.IsInRoleAsync(m.Usuario, global::OrqelithCommon.Constants.Roles.AdministradorGlobal) || (!Global(actor) && m.Rol != global::OrqelithCommon.Constants.Roles.Operador))
            throw new ForbiddenAppException("No autorizado para administrar esta cuenta.");
        ConcurrencyVersion.RequireMatch(dto.MembresiaVersion, m.RowVersion);
        if (m.Rol == global::OrqelithCommon.Constants.Roles.AdministradorEmpresa && (!dto.Activa || dto.Rol != global::OrqelithCommon.Constants.Roles.AdministradorEmpresa) &&
            !await db.Membresias.AnyAsync(x => x.OrganizacionId == org && x.UsuarioId != userId && x.Activa && x.Rol == global::OrqelithCommon.Constants.Roles.AdministradorEmpresa && x.Usuario.Activo, ct))
            throw new ConflictException("No puedes retirar el último administrador de la organización.");
        var permissions = Perms(dto.Rol, dto.Permisos, Global(actor));
        // Compare permission sets after validating the requested grants; order/duplicates are not access changes.
        var existingPermissions = m.Permisos.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var requestedPermissions = permissions.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var membershipChanged = m.Rol != dto.Rol || m.Activa != dto.Activa ||
            !existingPermissions.ToHashSet(StringComparer.Ordinal).SetEquals(requestedPermissions);
        if (membershipChanged)
        {
            var before = new
            {
                m.Rol,
                m.Permisos,
                m.Activa
            };
            m.Rol = dto.Rol;
            m.Permisos = permissions;
            m.Activa = dto.Activa;
            Audit(actor, org, "Membresia", userId, "MEMBRESIA_ACTUALIZADA", before, new
            {
                m.Rol,
                m.Permisos,
                m.Activa
            }, trace, reason);
            await Save(ct);
        }
        // Even on a no-op, reconcile inconsistent account state within the existing transaction.
        var hasAccess = await db.Membresias.AnyAsync(x => x.UsuarioId == userId && x.Activa && x.Organizacion.Activa, ct);
        var user = m.Usuario;
        var accountChanged = (!hasAccess && user.Activo) || (hasAccess && !user.Activo && user.SuspendidoPorOrganizacion);
        if (accountChanged)
        {
            var previous = new
            {
                user.Activo,
                user.SuspendidoPorOrganizacion
            };
            user.Activo = hasAccess;
            user.SuspendidoPorOrganizacion = !hasAccess;
            if (!(await users.UpdateAsync(user)).Succeeded)
                throw new ConflictException("No se pudo actualizar el acceso de la cuenta.");
            Audit(actor, org, "Usuario", userId, hasAccess ? "USUARIO_REACTIVADO_POR_MEMBRESIA" : "USUARIO_SUSPENDIDO_POR_MEMBRESIA", previous, new
            {
                user.Activo,
                user.SuspendidoPorOrganizacion
            }, trace, reason);
            await Save(ct);
        }
        // Keep existing sessions only when neither membership nor account access changed.
        if (membershipChanged || accountChanged)
            await Revoke(userId, ct);
    }
    public async Task AssignExisting(Guid org, string email, string role, string[]? permissions, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        GlobalOnly(actor);
        var authorized = await Access(org, actor, true, ct);
        db.Entry(authorized).State = EntityState.Detached;
        var user = await users.FindByEmailAsync(email.Trim()) ?? throw new NotFoundException("Usuario no encontrado.");
        var exists = await db.Membresias.AnyAsync(m => m.OrganizacionId == org && m.UsuarioId == user.Id, ct);
        if (exists)
            throw new ConflictException("La membresía ya existe. Edítala desde Usuarios.");
        await AddMember(org, new AltaMiembroDto(new AltaUsuarioOrganizacionDto
        {
            Email = email,
            VincularExistente = true,
            EnviarInvitacion = false
        }, role, permissions), actor, trace, ct);
    }
    public async Task<InvitacionResultadoDto> ResendInvite(Guid org, Guid userId, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        if (!MailEnabled)
            throw new ForbiddenAppException("El servicio de correo todavía no está disponible.");
        var entity = await Access(org, actor, true, ct);
        if (!entity.Activa)
            throw new BusinessException("Organización inactiva.");
        var membership = await db.Membresias.Include(m => m.Usuario).SingleOrDefaultAsync(m => m.OrganizacionId == org && m.UsuarioId == userId && m.Activa, ct)
            ?? throw new NotFoundException("Membresía no encontrada.");
        if ((!Global(actor) && membership.Rol != global::OrqelithCommon.Constants.Roles.Operador) || !membership.Usuario.Activo || membership.Usuario.EmailConfirmed)
            throw new ForbiddenAppException("No se puede reenviar la invitación para esta cuenta.");
        var sent = await Invite(membership.Usuario, true);
        Audit(actor, org, "Usuario", userId, "INVITACION_REENVIADA", null, new
        {
            Enviada = sent
        }, trace);
        await Save(ct);
        return new InvitacionResultadoDto(sent);
    }
    private Task<int> Revoke(Guid user, CancellationToken ct) => db.RefreshTokens.Where(r => r.UsuarioId == user && r.RevocadoUtc == null)
        .ExecuteUpdateAsync(s => s.SetProperty(r => r.RevocadoUtc, (DateTimeOffset?)DateTimeOffset.UtcNow), ct);
}
