using System;
using System.Data;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Flujos.Dto;
using OrqelithAuth.Modules.Flujos.Entities;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Estructura.Services;
using BusinessRoles = global::OrqelithCommon.Constants.Roles;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Flujos.Services;

// Generic administrative approval only. It never executes a payment, purchase or other domain command.
public sealed class FlujosService(AuthDbContext db)
{
    private const int Size = 50;
    private static int Offset(int page, int size) => page is >= 1 and <= 10000 && size is (10 or 20 or 50 or 100) ? (page - 1) * size : throw new BusinessException("Página o tamaño de página inválido.");
    private static string Text(string? value, int min, int max) => value?.Trim() is string s && s.Length >= min && s.Length <= max && !s.Any(char.IsControl)
        ? s : throw new BusinessException($"Indica texto válido de {min} a {max} caracteres.");
    private async Task Active(Guid org, CancellationToken ct)
    {
        if (org == Guid.Empty || !await db.Organizaciones.AnyAsync(o => o.Id == org && o.Activa, ct))
            throw new ForbiddenAppException("Organización no disponible.");
    }
    private IQueryable<Membresia> Eligible(Guid org) => db.Membresias.AsNoTracking().Where(m => m.OrganizacionId == org && m.Activa && m.Organizacion.Activa &&
        m.Usuario.Activo && !m.Usuario.SuspendidoPorOrganizacion && !m.Usuario.CuentaPersonal && !m.Usuario.CambioContrasenaPendiente &&
        (m.Usuario.EmailConfirmed || m.Usuario.ActivacionAdministrativa) && (m.Rol == BusinessRoles.AdministradorEmpresa || m.Rol == BusinessRoles.Operador));
    private async Task Approver(Guid org, Guid id, CancellationToken ct)
    {
        var member = await Eligible(org).Where(m => m.UsuarioId == id).Select(m => new
        {
            m.Rol,
            m.Permisos
        }).SingleOrDefaultAsync(ct);
        if (member is null || !FlujoRules.PuedeResolver(member.Rol, member.Permisos))
            throw new ConflictException("El responsable no tiene una membresía y permiso de decisión vigentes.");
    }
    private Task<bool> SolicitudesPausadas(Guid org, CancellationToken ct) =>
        db.ModulosOrganizacion.AsNoTracking().AnyAsync(m => m.OrganizacionId == org &&
            m.ModuloCodigo == BusinessModules.Flujos && !m.AdmiteAltas, ct);
    private static ReglaDto Map(ReglaFlujo r) => new(r.Codigo, r.Nombre, r.ResponsableId, r.Activa, r.Version, SegundoResponsableId: r.SegundoResponsableId);
    private static SolicitudDto Map(SolicitudFlujo s) => new(s.Id, s.ReglaCodigo, s.ReglaVersion, s.ReglaNombre, s.Titulo, s.Motivo, s.MotivoResolucion, s.SolicitanteId, s.ResponsableId, s.Estado, s.Version, s.CreadaUtc, s.ResueltaUtc, s.ResueltaPor, SiguienteResponsableId: s.SiguienteResponsableId, PrimerAprobadorId: s.PrimerAprobadorId);
    private static PaginaFlujoDto<T> Page<T>(Guid org, Guid ctx, int page, T[] rows, int size, int total) => new(org, ctx, page, rows.Length > size, rows.Take(size).ToArray())
    {
        TamanoPagina = size,
        TotalRegistros = total
    };

    public async Task<PaginaFlujoDto<ReglaDto>> Reglas(Guid org, Guid ctx, int page, bool admin, CancellationToken ct, string? busqueda = null, int size = Size)
    {
        var skip = Offset(page, size);
        await Active(org, ct);
        var query = db.ReglasFlujo.AsNoTracking().Where(r => r.OrganizacionId == org && (admin || r.Activa));
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var term = Text(busqueda, 1, 180);
            query = query.Where(r => r.Codigo.Contains(term) || r.Nombre.Contains(term));
        }
        var total = await query.CountAsync(ct);
        var rows = await query.OrderBy(r => r.Codigo).Skip(skip).Take(size + 1).ToListAsync(ct);
        var ids = rows.SelectMany(r => new[] {
r.ResponsableId,
r.SegundoResponsableId ?? r.ResponsableId
}).Distinct().ToArray();
        var names = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.NombreCompleto, ct);
        return Page(org, ctx, page, rows.Select(r => Map(r) with
        {
            ResponsableNombre = names.GetValueOrDefault(r.ResponsableId),
            SegundoResponsableNombre = r.SegundoResponsableId is Guid segundo ? names.GetValueOrDefault(segundo) : null
        }).ToArray(), size, total)
            with
        {
            AdmiteSolicitudes = !await SolicitudesPausadas(org, ct)
        };
    }
    public async Task<PaginaFlujoDto<SolicitudDto>> Solicitudes(Guid org, Guid ctx, Guid actor, bool admin, int page, CancellationToken ct, string? busqueda = null, string? estado = null, int size = Size)
    {
        var skip = Offset(page, size);
        await Active(org, ct);
        var query = db.SolicitudesFlujo.AsNoTracking().Where(s => s.OrganizacionId == org && (admin || s.SolicitanteId == actor || s.ResponsableId == actor || s.PrimerAprobadorId == actor));
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var term = Text(busqueda, 1, 180);
            query = query.Where(s => s.Titulo.Contains(term) || s.ReglaNombre.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(estado))
        {
            if (estado is not ("pendiente" or "aprobada" or "rechazada" or "cancelada"))
                throw new BusinessException("Estado inválido.");
            query = query.Where(s => s.Estado == estado);
        }
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(s => s.CreadaUtc).ThenBy(s => s.Id).Skip(skip).Take(size + 1).ToListAsync(ct);
        var ids = rows.SelectMany(s => new[] {
s.SolicitanteId,
s.ResponsableId
}).Distinct().ToArray();
        var names = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.NombreCompleto, ct);
        return Page(org, ctx, page, rows.Select(s => Map(s) with
        {
            SolicitanteNombre = names.GetValueOrDefault(s.SolicitanteId),
            ResponsableNombre = names.GetValueOrDefault(s.ResponsableId)
        }).ToArray(), size, total);
    }
    public async Task<PaginaFlujoDto<ResponsableDto>> Responsables(Guid org, Guid ctx, int page, CancellationToken ct, int size = Size)
    {
        var skip = Offset(page, size);
        await Active(org, ct);
        // Comma-delimited grants are matched exactly; no substring privilege escalation.
        var query = Eligible(org).Where(m => m.Rol == BusinessRoles.AdministradorEmpresa || ("," + m.Permisos + ",").Contains("," + Permissions.FlujosResolver + ","));
        var total = await query.CountAsync(ct);
        var rows = await query.OrderBy(m => m.Usuario.NombreCompleto).ThenBy(m => m.UsuarioId).Skip(skip).Take(size + 1)
            .Select(m => new ResponsableDto(m.UsuarioId, m.Usuario.NombreCompleto, m.Rol)).ToArrayAsync(ct);
        return Page(org, ctx, page, rows, size, total);
    }
    public async Task<ReglaDto> Guardar(Guid org, Guid actor, GuardarReglaDto dto, string trace, CancellationToken ct)
    {
        var code = EstructuraService.NormalizarCodigo(dto.Codigo);
        var name = Text(dto.Nombre, 1, 180);
        var reason = Text(dto.Motivo, 5, 500);
        if (dto.OrganizacionId != org || actor == Guid.Empty || dto.ContextoId == Guid.Empty)
            throw new ForbiddenAppException("Contexto inválido.");
        if (!dto.Activa.HasValue)
            throw new BusinessException("Indica el estado de la regla.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await Active(org, ct);
        var row = await db.ReglasFlujo.SingleOrDefaultAsync(r => r.OrganizacionId == org && r.Codigo == code, ct);
        if (row?.Version != dto.Version)
            throw new ConflictException("La regla cambió. Actualiza la consulta.");
        FlujoRules.VerificarResponsables(dto.ResponsableId, dto.SegundoResponsableId);
        if (dto.Activa.Value)
        {
            await Approver(org, dto.ResponsableId, ct);
            if (dto.SegundoResponsableId is Guid segundo)
                await Approver(org, segundo, ct);
        }
        else if (row is null || row.ResponsableId != dto.ResponsableId || row.SegundoResponsableId != dto.SegundoResponsableId)
            throw new BusinessException("Solo una regla existente puede inactivarse sin cambiar su responsable.");
        var before = row is null ? null : JsonSerializer.Serialize(Map(row));
        if (row is null)
        {
            row = new ReglaFlujo
            {
                OrganizacionId = org,
                Codigo = code
            };
            db.ReglasFlujo.Add(row);
        }
        row.Nombre = name;
        row.ResponsableId = dto.ResponsableId;
        row.SegundoResponsableId = dto.SegundoResponsableId;
        row.Activa = dto.Activa.Value;
        row.Version = Guid.NewGuid();
        row.ActualizadaUtc = DateTimeOffset.UtcNow;
        Audit(org, actor, "flujo.regla.guardada", "ReglaFlujo", code, before, JsonSerializer.Serialize(Map(row)), reason, trace);
        await Save(ct);
        await tx.CommitAsync(ct);
        return Map(row);
    }
    public async Task<SolicitudDto> Crear(Guid org, Guid actor, CrearSolicitudDto dto, string trace, CancellationToken ct)
    {
        if (dto.OrganizacionId != org || dto.ContextoId == Guid.Empty || actor == Guid.Empty)
            throw new ForbiddenAppException("Contexto inválido.");
        if (dto.Id == Guid.Empty || dto.ReglaVersion == Guid.Empty)
            throw new BusinessException("Identificador o versión inválidos.");
        if (dto.OrigenSolicitudId.HasValue != dto.OrigenVersion.HasValue || dto.OrigenSolicitudId == Guid.Empty || dto.OrigenVersion == Guid.Empty || dto.OrigenSolicitudId == dto.Id)
            throw new BusinessException("Origen de nueva solicitud inválido.");
        var code = EstructuraService.NormalizarCodigo(dto.ReglaCodigo);
        var title = Text(dto.Titulo, 1, 180);
        var reason = Text(dto.Motivo, 5, 500);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await Active(org, ct);
        var existing = await db.SolicitudesFlujo.AsNoTracking().SingleOrDefaultAsync(s => s.OrganizacionId == org && s.Id == dto.Id, ct);
        if (existing is not null)
        {
            // Compare original immutable payload, never return another actor's record.
            if (existing.SolicitanteId != actor || existing.ReglaCodigo != code || existing.ReglaVersion != dto.ReglaVersion || existing.Titulo != title ||
                existing.Motivo != reason)
                throw new ConflictException("Identificador de solicitud ya utilizado.");
            var existingKey = existing.Id.ToString();
            var previousLink = await db.EventosAuditoria.AsNoTracking().Where(e => e.OrganizacionId == org && e.Accion == "flujo.solicitud.reemitida" && e.EntidadId == existingKey).Select(e => e.Referencia).SingleOrDefaultAsync(ct);
            if (previousLink != dto.OrigenSolicitudId?.ToString())
                throw new ConflictException("Identificador de solicitud ya utilizado.");
            if (dto.OrigenSolicitudId is Guid originalId && !await db.SolicitudesFlujo.AsNoTracking().AnyAsync(s => s.OrganizacionId == org && s.Id == originalId && s.SolicitanteId == actor && s.Version == dto.OrigenVersion, ct))
                throw new ConflictException("Origen de la solicitud no coincide.");
            await tx.CommitAsync(ct);
            return Map(existing);
        }
        // Inside the same serializable transaction, after idempotent replay lookup.
        // A pause never prevents resolving or replaying an already registered request.
        if (await SolicitudesPausadas(org, ct))
            throw new ConflictException("Las nuevas solicitudes están pausadas para la organización.");
        SolicitudFlujo? origin = null;
        if (dto.OrigenSolicitudId is Guid originId)
        {
            origin = await db.SolicitudesFlujo.AsNoTracking().SingleOrDefaultAsync(s => s.OrganizacionId == org && s.Id == originId && s.SolicitanteId == actor, ct) ?? throw new NotFoundException("Solicitud de origen no encontrada.");
            if (origin.Version != dto.OrigenVersion || origin.ReglaCodigo != code || origin.Estado is not ("cancelada" or "rechazada"))
                throw new ConflictException("La solicitud de origen no admite una nueva emisión.");
            var originKey = originId.ToString();
            if (await db.EventosAuditoria.AnyAsync(e => e.OrganizacionId == org && e.Accion == "flujo.solicitud.reemitida" && e.Referencia == originKey, ct))
                throw new ConflictException("La solicitud ya tiene una nueva emisión.");
        }
        var rule = await db.ReglasFlujo.AsNoTracking().SingleOrDefaultAsync(r => r.OrganizacionId == org && r.Codigo == code, ct) ?? throw new NotFoundException("Regla no encontrada.");
        if (!rule.Activa || rule.Version != dto.ReglaVersion)
            throw new ConflictException("La regla cambió o está inactiva.");
        FlujoRules.VerificarResponsables(rule.ResponsableId, rule.SegundoResponsableId, actor);
        await Approver(org, rule.ResponsableId, ct);
        if (rule.SegundoResponsableId is Guid segundo)
            await Approver(org, segundo, ct);
        var row = new SolicitudFlujo
        {
            OrganizacionId = org,
            Id = dto.Id,
            ReglaCodigo = code,
            ReglaVersion = rule.Version,
            ReglaNombre = rule.Nombre,
            Titulo = title,
            Motivo = reason,
            SolicitanteId = actor,
            ResponsableId = rule.ResponsableId,
            SiguienteResponsableId = rule.SegundoResponsableId
        };
        db.SolicitudesFlujo.Add(row);
        Audit(org, actor, origin is null ? "flujo.solicitud.creada" : "flujo.solicitud.reemitida", "SolicitudFlujo", row.Id.ToString(), origin is null ? null : JsonSerializer.Serialize(Map(origin)), JsonSerializer.Serialize(Map(row)), reason, trace, origin?.Id.ToString());
        await Save(ct);
        await tx.CommitAsync(ct);
        return Map(row);
    }
    public async Task<SolicitudDto> Resolver(Guid org, Guid actor, Guid id, ResolverSolicitudDto dto, bool admin, string trace, CancellationToken ct)
    {
        if (dto.OrganizacionId != org || dto.ContextoId == Guid.Empty || actor == Guid.Empty)
            throw new ForbiddenAppException("Contexto inválido.");
        var reason = Text(dto.Motivo, 5, 500);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await Active(org, ct);
        var row = await db.SolicitudesFlujo.SingleOrDefaultAsync(s => s.OrganizacionId == org && s.Id == id && (admin || s.SolicitanteId == actor || s.ResponsableId == actor), ct)
            ?? throw new NotFoundException("Solicitud no encontrada.");
        if (row.Version != dto.Version || row.Estado != "pendiente")
            throw new ConflictException("La solicitud cambió o ya está cerrada.");
        var before = JsonSerializer.Serialize(Map(row));
        var auditAction = dto.Accion;
        switch (dto.Accion)
        {
            case "aprobar":
            case "rechazar":
                FlujoRules.VerificarDecision(row.Estado, row.SolicitanteId, row.ResponsableId, actor);
                await Approver(org, actor, ct);
                if (dto.Accion == "aprobar" && row.SiguienteResponsableId is Guid siguiente)
                {
                    FlujoRules.VerificarResponsables(row.ResponsableId, siguiente, row.SolicitanteId);
                    // Preserve the first decision in the same audited transaction. A subsequent
                    // inactive reviewer can be replaced by an administrator without skipping the stage.
                    row.PrimerAprobadorId = actor;
                    row.ResponsableId = siguiente;
                    row.SiguienteResponsableId = null;
                    auditAction = "aprobar.etapa";
                }
                else
                    row.Estado = dto.Accion == "aprobar" ? "aprobada" : "rechazada";
                break;
            case "cancelar":
                if (!admin && row.SolicitanteId != actor)
                    throw new ForbiddenAppException("No puedes cancelar esta solicitud.");
                row.Estado = "cancelada";
                break;
            case "reasignar":
                if (!admin)
                    throw new ForbiddenAppException("No puedes reasignar solicitudes.");
                if (dto.ResponsableId is not Guid next || next == row.SolicitanteId || next == row.ResponsableId || next == row.SiguienteResponsableId || next == row.PrimerAprobadorId)
                    throw new BusinessException("Selecciona otro responsable distinto del solicitante.");
                await Approver(org, next, ct);
                row.ResponsableId = next;
                break;
            default:
                throw new BusinessException("Acción inválida.");
        }
        if (row.Estado != "pendiente")
        {
            row.ResueltaUtc = DateTimeOffset.UtcNow;
            row.ResueltaPor = actor;
            row.MotivoResolucion = reason;
        }
        row.Version = Guid.NewGuid();
        Audit(org, actor, "flujo.solicitud." + auditAction, "SolicitudFlujo", row.Id.ToString(), before, JsonSerializer.Serialize(Map(row)), reason, trace);
        await Save(ct);
        await tx.CommitAsync(ct);
        return Map(row);
    }
    private void Audit(Guid org, Guid actor, string action, string entity, string id, string? before, string after, string reason, string trace, string? reference = null) =>
        db.EventosAuditoria.Add(new AuditEvent
        {
            OrganizacionId = org,
            ActorId = actor,
            Accion = action,
            Entidad = entity,
            EntidadId = id,
            Referencia = reference ?? id,
            ValoresAnteriores = before,
            ValoresNuevos = after,
            Motivo = reason,
            TransactionId = trace
        });
    private async Task Save(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("La operación cambió. Actualiza la consulta.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && sql.Number is 2601 or 2627 or 1205)
        {
            throw new ConflictException("Conflicto concurrente. Actualiza la consulta.");
        }
    }
}
