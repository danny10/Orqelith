using Microsoft.AspNetCore.Identity;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithAuth.Modules.Users.Services;
using System;
using System.Data;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Dto;
using OrqelithCommon.Contracts;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using CompanyRoles = OrqelithCommon.Constants.Roles;
namespace OrqelithAuth.Modules.Organizaciones.Services;

public sealed partial class OrganizacionesService
{
    // A company administrator manages operators only, in the selected source company.
    private async Task<Guid?> UserAdminScope(ClaimsPrincipal actor, CancellationToken ct)
    {
        if (Global(actor))
        {
            GlobalOnly(actor);
            return null;
        }
        var id = Context(actor) ?? throw new ForbiddenAppException("Selecciona una organización.");
        await Access(id, actor, true, ct);
        return id;
    }
    public async Task<PagedResponseDto<GestionUsuarioItem>> UserList(GestionUsuariosListDto request, ClaimsPrincipal actor, CancellationToken ct)
    {
        var scope = await UserAdminScope(actor, ct);
        if (scope.HasValue && request.OrganizacionId.HasValue && scope != request.OrganizacionId)
            throw new ForbiddenAppException("Organización no autorizada.");
        var org = scope ?? request.OrganizacionId;
        var actorId = actor.RequiredUserId();
        // Shared identity is editable only if the administrator controls every membership, including inactive ones.
        var editableIds = db.Users.Where(u => !db.Membresias.Any(m => m.UsuarioId == u.Id && (m.Rol != CompanyRoles.Operador || !db.Membresias.Any(a => a.UsuarioId == actorId && a.OrganizacionId == m.OrganizacionId && a.Activa && a.Organizacion.Activa && a.Rol == CompanyRoles.AdministradorEmpresa)))).Select(u => u.Id);
        var (sort, asc) = ListRules.Validate(request, "nombre", "nombre", "email", "rol", "organizacion", "activa", "usuarioactivo");
        var search = ListRules.Text(request.Busqueda, 256);
        var role = ListRules.Text(request.Rol, 40);
        var query = db.Membresias.AsNoTracking().Where(m => !org.HasValue || m.OrganizacionId == org.Value);
        if (search != null)
            query = query.Where(m => m.Usuario.NombreCompleto.Contains(search) || (m.Usuario.Email != null && m.Usuario.Email.Contains(search)) || ((!scope.HasValue || editableIds.Contains(m.UsuarioId)) && m.Usuario.NumeroDocumento != null && m.Usuario.NumeroDocumento.Contains(search)));
        if (role != null)
            query = query.Where(m => m.Rol == role);
        if (request.Activa.HasValue)
            query = query.Where(m => (m.Activa && m.Organizacion.Activa) == request.Activa.Value);
        if (request.UsuarioActivo.HasValue)
            query = query.Where(m => m.Usuario.Activo == request.UsuarioActivo.Value);
        var grouped = request.AgruparUsuarios && !scope.HasValue && !org.HasValue;
        var matched = query;
        // One matching membership per user BEFORE pagination. All other memberships are loaded only for this page.
        if (grouped)
            query = matched.Where(m => m.OrganizacionId == matched.Where(x => x.UsuarioId == m.UsuarioId).OrderByDescending(x => db.EventosAuditoria.Any(e => e.Accion == "USUARIO_CREADO" && e.EntidadId == x.UsuarioId.ToString() && e.OrganizacionId == x.OrganizacionId)).ThenBy(x => x.Organizacion.Nombre).ThenBy(x => x.OrganizacionId).Select(x => x.OrganizacionId).First());
        var total = await query.CountAsync(ct);
        var ordered = sort switch
        {
            "email" => asc ? query.OrderBy(m => m.Usuario.Email) : query.OrderByDescending(m => m.Usuario.Email),
            "rol" => asc ? query.OrderBy(m => m.Rol) : query.OrderByDescending(m => m.Rol),
            "organizacion" => asc ? query.OrderBy(m => m.Organizacion.Nombre) : query.OrderByDescending(m => m.Organizacion.Nombre),
            "activa" => asc ? query.OrderBy(m => m.Activa && m.Organizacion.Activa) : query.OrderByDescending(m => m.Activa && m.Organizacion.Activa),
            "usuarioactivo" => asc ? query.OrderBy(m => m.Usuario.Activo) : query.OrderByDescending(m => m.Usuario.Activo),
            _ => asc ? query.OrderBy(m => m.Usuario.NombreCompleto) : query.OrderByDescending(m => m.Usuario.NombreCompleto)
        };
        IQueryable<GestionUsuarioItem> Project(IQueryable<Membresia> q) => q.Select(m => new GestionUsuarioItem(m.UsuarioId, m.OrganizacionId, m.Organizacion.Nombre, m.Usuario.NombreCompleto, m.Usuario.Email, m.Rol, m.Permisos, m.Activa, m.Usuario.Activo, m.Usuario.EmailConfirmed, (!scope.HasValue || editableIds.Contains(m.UsuarioId)) ? m.Usuario.PhoneNumber : null, (!scope.HasValue || editableIds.Contains(m.UsuarioId)) ? m.Usuario.ConcurrencyStamp : null, (!scope.HasValue || editableIds.Contains(m.UsuarioId)) ? new DatosPersonalesDto
        {
            PrimerNombre = m.Usuario.PrimerNombre,
            SegundoNombre = m.Usuario.SegundoNombre,
            PrimerApellido = m.Usuario.PrimerApellido,
            SegundoApellido = m.Usuario.SegundoApellido,
            PaisDocumento = m.Usuario.PaisDocumento,
            TipoDocumento = m.Usuario.TipoDocumento,
            NumeroDocumento = m.Usuario.NumeroDocumento,
            Sexo = m.Usuario.Sexo,
            FechaNacimiento = m.Usuario.FechaNacimiento,
            PaisResidencia = m.Usuario.PaisResidencia,
            Departamento = m.Usuario.Departamento,
            Ciudad = m.Usuario.Ciudad,
            Direccion = m.Usuario.Direccion,
            Telefono = m.Usuario.PhoneNumber
        } : null, m.Usuario.ActivacionAdministrativa, m.Usuario.CambioContrasenaPendiente, m.Organizacion.Activa, null, null, m.Usuario.SuspendidoPorOrganizacion, m.RowVersion));
        var items = await Project(ordered.ThenBy(m => m.OrganizacionId).ThenBy(m => m.UsuarioId).Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina)).ToListAsync(ct);
        if (grouped && items.Count > 0)
        {
            var ids = items.Select(m => m.UsuarioId).ToArray();
            var idStrings = ids.Select(id => id.ToString()).ToArray();
            var all = await Project(db.Membresias.AsNoTracking().Where(m => ids.Contains(m.UsuarioId))).ToListAsync(ct);
            // Origin is shown only when historical creation evidence actually exists, never guessed from GUIDs.
            var origins = await db.EventosAuditoria.AsNoTracking().Where(e => e.Accion == "USUARIO_CREADO" && e.EntidadId != null && idStrings.Contains(e.EntidadId) && e.OrganizacionId.HasValue).OrderBy(e => e.CreadaUtc).ThenBy(e => e.Id).Select(e => new
            {
                e.EntidadId,
                e.OrganizacionId
            }).ToListAsync(ct);
            items = items.Select(row =>
            {
                var memberships = all.Where(m => m.UsuarioId == row.UsuarioId).OrderBy(m => m.Organizacion).ThenBy(m => m.OrganizacionId).ToArray();
                var origin = origins.FirstOrDefault(e => e.EntidadId == row.UsuarioId.ToString() && memberships.Any(m => m.OrganizacionId == e.OrganizacionId))?.OrganizacionId;
                return row with
                {
                    Membresias = memberships,
                    OrganizacionOrigenId = origin
                };
            }).ToList();
        }
        return PagedResponseDto<GestionUsuarioItem>.Create(request.Pagina, request.TamanoPagina, total, items);
    }
    public async Task<PagedResponseDto<DestinoItem>> Destinations(DestinosListDto request, ClaimsPrincipal actor, CancellationToken ct)
    {
        var scope = await UserAdminScope(actor, ct);
        var (sort, asc) = ListRules.Validate(request, "nombre", "nombre");
        var text = ListRules.Text(request.Nombre, 180);
        var actorId = actor.RequiredUserId();
        var query = db.Organizaciones.AsNoTracking().Where(o => (!request.SoloActivas && !scope.HasValue) || o.Activa);
        if (scope.HasValue)
            query = query.Where(o => db.Membresias.Any(m => m.UsuarioId == actorId && m.OrganizacionId == o.Id && m.Activa && m.Rol == CompanyRoles.AdministradorEmpresa));
        if (text != null)
            query = query.Where(o => o.Nombre.Contains(text));
        var total = await query.CountAsync(ct);
        var items = await (asc ? query.OrderBy(o => o.Nombre) : query.OrderByDescending(o => o.Nombre)).ThenBy(o => o.Id).Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina).Select(o => new DestinoItem(o.Id, o.Nombre)).ToListAsync(ct);
        return PagedResponseDto<DestinoItem>.Create(request.Pagina, request.TamanoPagina, total, items);
    }
    private async Task<Membresia> Source(MembresiaSeleccionDto item, ClaimsPrincipal actor, CancellationToken ct)
    {
        await Access(item.OrganizacionId, actor, true, ct);
        if (item.UsuarioId == actor.RequiredUserId())
            throw new ForbiddenAppException("No puedes modificar tu propia membresía.");
        var member = await db.Membresias.Include(m => m.Usuario).SingleOrDefaultAsync(m => m.OrganizacionId == item.OrganizacionId && m.UsuarioId == item.UsuarioId, ct) ?? throw new NotFoundException("Membresía no encontrada.");
        if (member.Usuario.CuentaPersonal || (!Global(actor) && member.Rol != CompanyRoles.Operador) || await users.IsInRoleAsync(member.Usuario, CompanyRoles.AdministradorGlobal))
            throw new ForbiddenAppException("No autorizado para administrar esta cuenta.");
        return member;
    }
    public async Task<ResultadoLoteUsuariosDto> ApplyBatch(LoteMembresiasDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Motivo) || dto.Motivo.Length > 500)
            throw new BusinessException("Motivo obligatorio.");
        if (dto.Seleccion is null || dto.Seleccion.Length is < 1 or > 100 || dto.Seleccion.Any(x => x is null) || dto.Seleccion.Select(x => (x.OrganizacionId, x.UsuarioId)).Distinct().Count() != dto.Seleccion.Length || dto.DestinoId.HasValue == dto.Activa.HasValue)
            throw new BusinessException("Selecciona entre 1 y 100 membresías y una única acción.");
        if (dto.DestinoId.HasValue && dto.Seleccion.Select(x => x.UsuarioId).Distinct().Count() != dto.Seleccion.Length)
            throw new BusinessException("Selecciona una sola membresía de origen por usuario.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var scope = await UserAdminScope(actor, ct);
        var processed = 0;
        var omitted = 0;
        if (dto.DestinoId is Guid dest)
        {
            var target = await db.Organizaciones.SingleOrDefaultAsync(o => o.Id == dest && o.Activa, ct) ?? throw new NotFoundException("Organización de destino no disponible.");
            if (scope.HasValue && !await db.Membresias.AnyAsync(m => m.OrganizacionId == dest && m.UsuarioId == actor.RequiredUserId() && m.Activa && m.Rol == CompanyRoles.AdministradorEmpresa, ct))
                throw new ForbiddenAppException("No autorizado en la organización de destino.");
            foreach (var item in dto.Seleccion)
            {
                var source = await Source(item, actor, ct);
                ConcurrencyVersion.RequireMatch(item.MembresiaVersion, source.RowVersion);
                if (!source.Activa || !source.Usuario.Activo || !source.Usuario.AccesoHabilitado || !await db.Organizaciones.AnyAsync(o => o.Id == source.OrganizacionId && o.Activa, ct))
                    throw new BusinessException("Solo se asignan cuentas habilitadas, activas y con membresía activa.");
                if (await db.Membresias.AnyAsync(m => m.OrganizacionId == dest && m.UsuarioId == item.UsuarioId, ct))
                    throw new ConflictException("Una cuenta ya tiene membresía en el destino. Edítala desde el listado.");
                var perms = Perms(source.Rol, source.Permisos.Split(',', StringSplitOptions.RemoveEmptyEntries), Global(actor));
                db.Membresias.Add(new Membresia
                {
                    OrganizacionId = target.Id,
                    UsuarioId = item.UsuarioId,
                    Rol = source.Rol,
                    Permisos = perms,
                    Activa = true
                });
                Audit(actor, target.Id, "Membresia", item.UsuarioId, "MEMBRESIA_ASIGNADA", null, new
                {
                    source.Rol,
                    Permisos = perms,
                    Activa = true,
                    Origen = item.OrganizacionId
                }, trace, dto.Motivo.Trim());
                await Save(ct);
                await Revoke(item.UsuarioId, ct);
                processed++;
            }
        }
        else
            foreach (var item in dto.Seleccion)
            {
                var member = await Source(item, actor, ct);
                ConcurrencyVersion.RequireMatch(item.MembresiaVersion, member.RowVersion);
                // Only state changes are requested by this branch; never skip scope or organization checks.
                var active = dto.Activa!.Value;
                if (member.Activa == active)
                {
                    var entity = await Access(item.OrganizacionId, actor, true, ct);
                    if (!entity.Activa)
                        throw new BusinessException("Organización inactiva.");
                    omitted++;
                    continue;
                }
                await ChangeMemberCore(item.OrganizacionId, item.UsuarioId, new CambiarMiembroDto(member.Rol, member.Permisos.Split(',', StringSplitOptions.RemoveEmptyEntries), active, item.MembresiaVersion), actor, trace, ct, dto.Motivo.Trim());
                processed++;
            }
        await tx.CommitAsync(ct);
        return new(processed, omitted);
    }
    public async Task EditAccess(Guid org, Guid id, EditarAccesoDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await UserAdminScope(actor, ct);
        var member = await Source(new(org, id), actor, ct);
        ConcurrencyVersion.RequireMatch(dto.Cambios.MembresiaVersion, member.RowVersion);
        if (member.Rol != dto.RolAnterior || member.Permisos != dto.PermisosAnteriores || member.Activa != dto.ActivaAnterior)
            throw new ConflictException("La membresía cambió. Actualiza el listado.");
        await ChangeMemberCore(org, id, dto.Cambios, actor, trace, ct);
        await tx.CommitAsync(ct);
    }
    private static object AccountSnapshot(Usuario user) => new
    {
        user.NombreCompleto,
        user.Email,
        user.PhoneNumber,
        user.Activo,
        user.SuspendidoPorOrganizacion
    };
    public async Task EditAccount(Guid org, Guid id, EditarCuentaDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var scope = await UserAdminScope(actor, ct);
        var member = await Source(new(org, id), actor, ct);
        var user = member.Usuario;
        if (scope.HasValue)
        {
            var actorId = actor.RequiredUserId();
            if (await db.Membresias.AnyAsync(m => m.UsuarioId == id && (m.Rol != CompanyRoles.Operador || !db.Membresias.Any(a => a.UsuarioId == actorId && a.OrganizacionId == m.OrganizacionId && a.Activa && a.Organizacion.Activa && a.Rol == CompanyRoles.AdministradorEmpresa)), ct))
                throw new ForbiddenAppException("La identidad pertenece a organizaciones fuera de tu administración; solo Global puede editarla.");
        }
        if (string.IsNullOrWhiteSpace(dto.NombreCompleto) || dto.NombreCompleto.Trim().Length > 180)
            throw new BusinessException("Nombre obligatorio.");
        if (string.IsNullOrWhiteSpace(dto.Version))
            throw new BusinessException("Versión de cuenta obligatoria.");
        if (dto.Version != user.ConcurrencyStamp)
            throw new ConflictException("La cuenta fue modificada. Actualiza el listado.");
        var before = AccountSnapshot(user);
        var personalBefore = DatosPersonales.Read(user);
        if (dto.DatosPersonales is { } personal)
        {
            DatosPersonales.Validate(personal);
            await UniqueDocument(personal, id, ct);
            DatosPersonales.Apply(user, personal);
        }
        else if (user.NumeroDocumento is not null)
            throw new BusinessException("Completa los datos personales para editar esta cuenta.");
        else
            user.NombreCompleto = dto.NombreCompleto.Trim();
        var phone = dto.DatosPersonales is not null ? user.PhoneNumber : string.IsNullOrWhiteSpace(dto.Telefono) ? null : dto.Telefono.Trim();
        if (user.PhoneNumber != phone)
        {
            user.PhoneNumber = phone;
            user.PhoneNumberConfirmed = false;
        }
        IdentityResult result;
        try
        {
            result = await users.UpdateAsync(user);
        }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 2601 or 2627)
        {
            throw new ConflictException("Ya existe una cuenta con ese documento.");
        }
        if (!result.Succeeded)
            throw new ConflictException("No se pudo actualizar la cuenta.");
        var personalAfter = DatosPersonales.Read(user);
        var changed = typeof(DatosPersonalesDto).GetProperties().Where(p => !Equals(p.GetValue(personalBefore), p.GetValue(personalAfter))).Select(p => p.Name).ToArray();
        foreach (var orgId in await db.Membresias.Where(m => m.UsuarioId == id).Select(m => m.OrganizacionId).ToListAsync(ct))
            Audit(actor, orgId, "Usuario", id, "USUARIO_ACTUALIZADO", before, new
            {
                user.NombreCompleto,
                user.Email,
                user.PhoneNumber,
                user.Activo,
                CamposPersonalesModificados = changed
            }, trace);
        await Save(ct);
        await tx.CommitAsync(ct);
    }
    public async Task<ResultadoLoteUsuariosDto> AccountState(EstadoCuentasDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        GlobalOnly(actor);
        if (string.IsNullOrWhiteSpace(dto.Motivo) || dto.Motivo.Length > 500)
            throw new BusinessException("Motivo obligatorio.");
        if (dto.Usuarios is null || dto.Usuarios.Length is < 1 or > 100 || dto.Usuarios.Distinct().Count() != dto.Usuarios.Length)
            throw new BusinessException("Selección inválida.");
        if (dto.Versiones is null || dto.Versiones.Count != dto.Usuarios.Length ||
            dto.Usuarios.Any(id => !dto.Versiones.TryGetValue(id, out var version) || string.IsNullOrWhiteSpace(version)))
            throw new BusinessException("Cada cuenta seleccionada requiere su versión.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var processed = 0;
        var omitted = 0;
        foreach (var id in dto.Usuarios)
        {
            var user = await users.FindByIdAsync(id.ToString()) ?? throw new NotFoundException("Cuenta no encontrada.");
            if (id == actor.RequiredUserId() || await users.IsInRoleAsync(user, CompanyRoles.AdministradorGlobal))
                throw new ForbiddenAppException("Cuenta no administrable desde esta vista.");
            if (dto.Versiones[id] != user.ConcurrencyStamp)
                throw new ConflictException(ConcurrencyVersion.ConflictMessage);
            var memberships = await db.Membresias.Where(m => m.UsuarioId == id).ToListAsync(ct);
            if (memberships.Count == 0)
                throw new ConflictException("La cuenta no tiene organización.");
            var hasActiveOrganization = await db.Membresias.AnyAsync(m => m.UsuarioId == id && m.Activa && m.Organizacion.Activa, ct);
            if (dto.Activo && !memberships.Any(m => m.Activa))
                throw new ConflictException("La cuenta necesita una membresía habilitada.");
            var nextActive = dto.Activo && hasActiveOrganization;
            var nextSuspended = dto.Activo && !hasActiveOrganization;
            // An explicit manual disable of an automatically suspended account is a real change.
            if (user.Activo == nextActive && user.SuspendidoPorOrganizacion == nextSuspended)
            {
                omitted++;
                continue;
            }
            if (!dto.Activo)
                foreach (var m in memberships.Where(m => m.Activa && m.Rol == CompanyRoles.AdministradorEmpresa))
                    if (await db.Organizaciones.AnyAsync(o => o.Id == m.OrganizacionId && o.Activa, ct) && !await db.Membresias.AnyAsync(x => x.OrganizacionId == m.OrganizacionId && x.UsuarioId != id && x.Activa && x.Rol == CompanyRoles.AdministradorEmpresa && x.Usuario.Activo, ct))
                        throw new ConflictException("No puedes desactivar al último administrador de una empresa activa.");
            var before = AccountSnapshot(user);
            user.Activo = nextActive;
            user.SuspendidoPorOrganizacion = nextSuspended;
            var result = await users.UpdateAsync(user);
            if (!result.Succeeded)
                throw new ConflictException("La cuenta fue modificada.");
            foreach (var m in memberships)
                Audit(actor, m.OrganizacionId, "Usuario", id, dto.Activo ? (user.Activo ? "USUARIO_REACTIVADO" : "USUARIO_HABILITADO_PENDIENTE_ORGANIZACION") : "USUARIO_DESACTIVADO", before, AccountSnapshot(user), trace, dto.Motivo.Trim());
            await Save(ct);
            await Revoke(id, ct);
            processed++;
        }
        await tx.CommitAsync(ct);
        return new(processed, omitted);
    }
}
