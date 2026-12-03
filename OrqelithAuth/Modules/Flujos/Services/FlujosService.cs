using OrqelithCommon.Helpers;
using OrqelithAuth.Modules.Flujos.Repository;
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
using BusinessRoles = OrqelithCommon.Constants.Roles;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Flujos.Services;

// Generic administrative approval only. It never executes a payment, purchase or other domain command.
public sealed class FlujosService(FlujosRepository repository, TimeProvider? clock = null) : IFlujosService
{
    private const int Size = 50;
    private static int Offset(int page, int size) => page is >= 1 and <= 10000 && size is (10 or 20 or 50 or 100) ? (page - 1) * size : throw new BusinessException("Página o tamaño de página inválido.");
    private static string Text(string? value, int min, int max) => value?.Trim() is string s && s.Length >= min && s.Length <= max && !s.Any(char.IsControl)
        ? s : throw new BusinessException($"Indica texto válido de {min} a {max} caracteres.");
    private async Task Active(Guid org, CancellationToken ct)
    {
        if (org == Guid.Empty || !await repository.ActiveAsync(org, ct))
            throw new ForbiddenAppException("Organización no disponible.");
    }
    private async Task Approver(Guid org, Guid id, CancellationToken ct)
    {
        var member = await repository.ReviewerAsync(org, id, ct);
        if (member is null || !FlujoRules.PuedeResolver(member.Rol, member.Permisos))
            throw new ConflictException("El responsable no tiene una membresía y permiso de decisión vigentes.");
    }
    private Task<bool> SolicitudesPausadas(Guid org, CancellationToken ct) =>
        repository.PausedAsync(org, ct);
    private static ReglaDto Map(ReglaFlujo r) => new(r.Codigo, r.Nombre, r.ResponsableId, r.Activa, r.Version, SegundoResponsableId: r.SegundoResponsableId);
    private static SolicitudDto Map(SolicitudFlujo s) => new(s.Id, s.ReglaCodigo, s.ReglaVersion, s.ReglaNombre, s.Titulo, s.Motivo, s.MotivoResolucion, s.SolicitanteId, s.ResponsableId, s.Estado, s.Version, s.CreadaUtc, s.ResueltaUtc, s.ResueltaPor, SiguienteResponsableId: s.SiguienteResponsableId, PrimerAprobadorId: s.PrimerAprobadorId);
    private static PaginaFlujoDto<T> Page<T>(Guid org, Guid ctx, int page, T[] rows, int size, int total) => new(org, ctx, page, rows.Length > size, rows.Take(size).ToArray())
    {
        TamanoPagina = size,
        TotalRegistros = total
    };

    public async Task<PaginaFlujoDto<ReglaDto>> Reglas(Guid org, Guid ctx, int page, bool admin, CancellationToken ct, string? busqueda = null, int size = Size, string? code = null, bool? active = null, bool paginated = true)
    {
        var skip = Offset(page, size);
        await Active(org, ct);
        var term = string.IsNullOrWhiteSpace(busqueda) ? null : Text(busqueda, 1, 180);
        var (total, rows) = await repository.RulesAsync(org, admin, term, skip, size, ct, code is null ? null : OrqelithCommon.Helpers.CodeNormalizer.Normalize(code), active, paginated);
        var ids = rows.SelectMany(r => new[] {
r.ResponsableId,
r.SegundoResponsableId ?? r.ResponsableId
}).Distinct().ToArray();
        var names = await repository.NamesAsync(ids, ct);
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
    public async Task<PaginaFlujoDto<SolicitudDto>> Solicitudes(Guid org, Guid ctx, Guid actor, bool admin, int page, CancellationToken ct, string? busqueda = null, string? estado = null, int size = Size, Guid? id = null, bool paginated = true)
    {
        var skip = Offset(page, size);
        await Active(org, ct);
        var term = string.IsNullOrWhiteSpace(busqueda) ? null : Text(busqueda, 1, 180);
        if (!string.IsNullOrWhiteSpace(estado) && estado is not (FlujoStatus.Pending or FlujoStatus.Approved or FlujoStatus.Rejected or FlujoStatus.Cancelled))
            throw new BusinessException("Estado inválido.");
        var (total, rows) = await repository.RequestsAsync(org, actor, admin, term, string.IsNullOrWhiteSpace(estado) ? null : estado, skip, size, ct, id, paginated);
        var ids = rows.SelectMany(s => new[] {
s.SolicitanteId,
s.ResponsableId
}).Distinct().ToArray();
        var names = await repository.NamesAsync(ids, ct);
        return Page(org, ctx, page, rows.Select(s => Map(s) with
        {
            SolicitanteNombre = names.GetValueOrDefault(s.SolicitanteId),
            ResponsableNombre = names.GetValueOrDefault(s.ResponsableId)
        }).ToArray(), size, total);
    }
    public async Task<PaginaFlujoDto<ResponsableDto>> Responsables(Guid org, Guid ctx, int page, CancellationToken ct, int size = Size, Guid? id = null, string? term = null, bool paginated = true)
    {
        var skip = Offset(page, size);
        await Active(org, ct);
        var (total, rows) = await repository.ReviewersAsync(org, skip, size, ct, id, OrqelithCommon.Dto.ListRules.Text(term, 180), paginated);
        return Page(org, ctx, page, rows, size, total);
    }
    public async Task<IReadOnlyList<ReglaDto>> SearchRules(Guid org, Guid ctx, bool admin, RulesListDto request, CancellationToken ct) =>
        (await Reglas(org, ctx, 1, admin, ct, request.Busqueda, 100, request.Codigo, request.Activa, paginated: false)).Items;
    public async Task<IReadOnlyList<SolicitudDto>> SearchRequests(Guid org, Guid ctx, Guid actor, bool admin, RequestsListDto request, CancellationToken ct) =>
        (await Solicitudes(org, ctx, actor, admin, 1, ct, request.Busqueda, request.Estado, 100, request.Id, paginated: false)).Items;
    public async Task<IReadOnlyList<ResponsableDto>> SearchReviewers(Guid org, Guid ctx, ReviewersListDto request, CancellationToken ct) =>
        (await Responsables(org, ctx, 1, ct, 100, request.UsuarioId, request.Busqueda, paginated: false)).Items;

    public async Task<ReglaDto> Guardar(Guid org, Guid actor, GuardarReglaDto dto, string trace, CancellationToken ct)
    {
        var code = OrqelithCommon.Helpers.CodeNormalizer.Normalize(dto.Codigo);
        var reason = Text(dto.Motivo, 5, 500);
        if (dto.OrganizacionId != org || actor == Guid.Empty || dto.ContextoId == Guid.Empty)
            throw new ForbiddenAppException("Contexto inválido.");
        await using var tx = await repository.BeginAsync(ct);
        await Active(org, ct);
        var row = await repository.RuleAsync(org, code, true, ct);
        if (row?.Version != dto.Version)
            throw new ConflictException("La regla cambió. Actualiza la consulta.");
        var name = Text(dto.Has(nameof(dto.Nombre)) ? dto.Nombre : row?.Nombre, 1, 180);
        var responsible = (dto.Has(nameof(dto.ResponsableId)) ? dto.ResponsableId : row?.ResponsableId) ?? throw new BusinessException("Responsable obligatorio.");
        var second = dto.Has(nameof(dto.SegundoResponsableId)) ? dto.SegundoResponsableId : row?.SegundoResponsableId;
        var active = (dto.Has(nameof(dto.Activa)) ? dto.Activa : row?.Activa) ?? throw new BusinessException("Indica el estado de la regla.");
        FlujoRules.VerificarResponsables(responsible, second);
        if (active)
        {
            await Approver(org, responsible, ct);
            if (second is Guid segundo)
                await Approver(org, segundo, ct);
        }
        else if (row is null || row.ResponsableId != responsible || row.SegundoResponsableId != second)
            throw new BusinessException("Solo una regla existente puede inactivarse sin cambiar su responsable.");
        var before = row is null ? null : JsonSerializer.Serialize(Map(row));
        if (row is null)
        {
            row = new ReglaFlujo
            {
                OrganizacionId = org,
                Codigo = code
            };
            repository.Add(row);
        }
        row.Nombre = name;
        row.ResponsableId = responsible;
        row.SegundoResponsableId = second;
        row.Activa = active;
        row.Version = Guid.NewGuid();
        row.ActualizadaUtc = (clock ?? TimeProvider.System).GetUtcNow();
        Audit(org, actor, "flujo.regla.guardada", "ReglaFlujo", code, before, JsonSerializer.Serialize(Map(row)), reason, trace);
        await Save(ct);
        await tx.CommitAsync(ct);
        return Map(row);
    }
    public async Task<SolicitudDto> Crear(Guid org, Guid actor, CrearSolicitudDto dto, string trace, CancellationToken ct)
    {
        ValidateCreation(org, actor, dto);
        var code = OrqelithCommon.Helpers.CodeNormalizer.Normalize(dto.ReglaCodigo);
        var title = Text(dto.Titulo, 1, 180);
        var reason = Text(dto.Motivo, 5, 500);
        await using var tx = await repository.BeginAsync(ct);
        await Active(org, ct);
        var existing = await repository.RequestAsync(org, dto.Id, null, ct);
        if (existing is not null)
        {
            await ValidateReplayAsync(org, actor, dto, existing, code, title, reason, ct);
            await tx.CommitAsync(ct);
            return Map(existing);
        }
        // Inside the same serializable transaction, after idempotent replay lookup.
        // A pause never prevents resolving or replaying an already registered request.
        if (await SolicitudesPausadas(org, ct))
            throw new ConflictException("Las nuevas solicitudes están pausadas para la organización.");
        var origin = await FindReissueOriginAsync(org, actor, dto, code, ct);
        var rule = await repository.RuleAsync(org, code, false, ct) ?? throw new NotFoundException("Regla no encontrada.");
        if (!rule.Activa || rule.Version != dto.ReglaVersion)
            throw new ConflictException("La regla cambió o está inactiva.");
        FlujoRules.VerificarResponsables(rule.ResponsableId, rule.SegundoResponsableId, actor);
        await Approver(org, rule.ResponsableId, ct);
        if (rule.SegundoResponsableId is Guid segundo)
            await Approver(org, segundo, ct);
        var row = new SolicitudFlujo
        {
            CreadaUtc = (clock ?? TimeProvider.System).GetUtcNow(),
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
        repository.Add(row);
        Audit(org, actor, origin is null ? "flujo.solicitud.creada" : "flujo.solicitud.reemitida", "SolicitudFlujo", row.Id.ToString(), origin is null ? null : JsonSerializer.Serialize(Map(origin)), JsonSerializer.Serialize(Map(row)), reason, trace, origin?.Id.ToString());
        await Save(ct);
        await tx.CommitAsync(ct);
        return Map(row);
    }
    private static void ValidateCreation(Guid org, Guid actor, CrearSolicitudDto dto)
    {
        if (dto.OrganizacionId != org || dto.ContextoId == Guid.Empty || actor == Guid.Empty)
            throw new ForbiddenAppException("Contexto inválido.");
        if (dto.Id == Guid.Empty || dto.ReglaVersion == Guid.Empty)
            throw new BusinessException("Identificador o versión inválidos.");
        if (dto.OrigenSolicitudId.HasValue != dto.OrigenVersion.HasValue || dto.OrigenSolicitudId == Guid.Empty || dto.OrigenVersion == Guid.Empty || dto.OrigenSolicitudId == dto.Id)
            throw new BusinessException("Origen de nueva solicitud inválido.");
    }

    private async Task ValidateReplayAsync(Guid org, Guid actor, CrearSolicitudDto dto, SolicitudFlujo existing,
        string code, string title, string reason, CancellationToken ct)
    {
        // Compare original immutable payload, never return another actor's record.
        if (existing.SolicitanteId != actor || existing.ReglaCodigo != code || existing.ReglaVersion != dto.ReglaVersion || existing.Titulo != title ||
            existing.Motivo != reason)
            throw new ConflictException("Identificador de solicitud ya utilizado.");
        var existingKey = existing.Id.ToString();
        var previousLink = await repository.OriginLinkAsync(org, existingKey, ct);
        if (previousLink != dto.OrigenSolicitudId?.ToString())
            throw new ConflictException("Identificador de solicitud ya utilizado.");
        if (dto.OrigenSolicitudId is Guid originalId && !await repository.OriginMatchesAsync(org, originalId, actor, dto.OrigenVersion, ct))
            throw new ConflictException("Origen de la solicitud no coincide.");
    }

    private async Task<SolicitudFlujo?> FindReissueOriginAsync(Guid org, Guid actor,
        CrearSolicitudDto dto, string code, CancellationToken ct)
    {
        SolicitudFlujo? origin = null;
        if (dto.OrigenSolicitudId is Guid originId)
        {
            origin = await repository.RequestAsync(org, originId, actor, ct) ?? throw new NotFoundException("Solicitud de origen no encontrada.");
            if (origin.Version != dto.OrigenVersion || origin.ReglaCodigo != code || origin.Estado is not (FlujoStatus.Cancelled or FlujoStatus.Rejected))
                throw new ConflictException("La solicitud de origen no admite una nueva emisión.");
            var originKey = originId.ToString();
            if (await repository.ReissuedAsync(org, originKey, ct))
                throw new ConflictException("La solicitud ya tiene una nueva emisión.");
        }
        return origin;
    }

    public async Task<SolicitudDto> Resolver(Guid org, Guid actor, Guid id, ResolverSolicitudDto dto, bool admin, string trace, CancellationToken ct)
    {
        if (dto.OrganizacionId != org || dto.ContextoId == Guid.Empty || actor == Guid.Empty)
            throw new ForbiddenAppException("Contexto inválido.");
        var reason = Text(dto.Motivo, 5, 500);
        await using var tx = await repository.BeginAsync(ct);
        await Active(org, ct);
        var row = await repository.DecisionAsync(org, id, actor, admin, ct)
            ?? throw new NotFoundException("Solicitud no encontrada.");
        if (row.Version != dto.Version || row.Estado != FlujoStatus.Pending)
            throw new ConflictException("La solicitud cambió o ya está cerrada.");
        var before = JsonSerializer.Serialize(Map(row));
        var auditAction = await ApplyDecisionAsync(org, actor, row, dto, admin, ct);
        if (row.Estado != FlujoStatus.Pending)
        {
            row.ResueltaUtc = (clock ?? TimeProvider.System).GetUtcNow();
            row.ResueltaPor = actor;
            row.MotivoResolucion = reason;
        }
        row.Version = Guid.NewGuid();
        Audit(org, actor, "flujo.solicitud." + auditAction, "SolicitudFlujo", row.Id.ToString(), before, JsonSerializer.Serialize(Map(row)), reason, trace);
        await Save(ct);
        await tx.CommitAsync(ct);
        return Map(row);
    }
    private async Task<string> ApplyDecisionAsync(Guid org, Guid actor, SolicitudFlujo row,
        ResolverSolicitudDto dto, bool admin, CancellationToken ct)
    {
        var auditAction = dto.Accion;
        switch (dto.Accion)
        {
            case FlujoAction.Approve:
            case FlujoAction.Reject:
                FlujoRules.VerificarDecision(row.Estado, row.SolicitanteId, row.ResponsableId, actor);
                await Approver(org, actor, ct);
                if (dto.Accion == FlujoAction.Approve && row.SiguienteResponsableId is Guid siguiente)
                {
                    FlujoRules.VerificarResponsables(row.ResponsableId, siguiente, row.SolicitanteId);
                    // Preserve the first decision in the same audited transaction. A subsequent
                    // inactive reviewer can be replaced by an administrator without skipping the stage.
                    row.PrimerAprobadorId = actor;
                    row.ResponsableId = siguiente;
                    row.SiguienteResponsableId = null;
                    auditAction = FlujoAction.ApproveStage;
                }
                else
                    row.Estado = dto.Accion == FlujoAction.Approve ? FlujoStatus.Approved : FlujoStatus.Rejected;
                break;
            case FlujoAction.Cancel:
                if (!admin && row.SolicitanteId != actor)
                    throw new ForbiddenAppException("No puedes cancelar esta solicitud.");
                row.Estado = FlujoStatus.Cancelled;
                break;
            case FlujoAction.Reassign:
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
        return auditAction;
    }
    private void Audit(Guid org, Guid actor, string action, string entity, string id, string? before, string after, string reason, string trace, string? reference = null) =>
        repository.AddAudit(new AuditEvent
        {
            CreadaUtc = (clock ?? TimeProvider.System).GetUtcNow(),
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
            await repository.SaveAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("La operación cambió. Actualiza la consulta.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && (SqlServerErrorCodes.IsUniqueViolation(sql.Number) || SqlServerErrorCodes.IsDeadlock(sql.Number)))
        {
            throw new ConflictException("Conflicto concurrente. Actualiza la consulta.");
        }
    }
}
