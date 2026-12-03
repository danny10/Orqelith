using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Flujos.Dto;

namespace OrqelithAuth.Modules.Flujos.Services;

public interface IFlujosService
{
    Task<PaginaFlujoDto<ReglaDto>> Reglas(Guid org, Guid ctx, int page, bool admin, CancellationToken ct, string? busqueda = null, int size = 50, string? code = null, bool? active = null, bool paginated = true);
    Task<PaginaFlujoDto<SolicitudDto>> Solicitudes(Guid org, Guid ctx, Guid actor, bool admin, int page, CancellationToken ct, string? busqueda = null, string? estado = null, int size = 50, Guid? id = null, bool paginated = true);
    Task<PaginaFlujoDto<ResponsableDto>> Responsables(Guid org, Guid ctx, int page, CancellationToken ct, int size = 50, Guid? id = null, string? term = null, bool paginated = true);
    Task<IReadOnlyList<ReglaDto>> SearchRules(Guid org, Guid ctx, bool admin, RulesListDto request, CancellationToken ct);
    Task<IReadOnlyList<SolicitudDto>> SearchRequests(Guid org, Guid ctx, Guid actor, bool admin, RequestsListDto request, CancellationToken ct);
    Task<IReadOnlyList<ResponsableDto>> SearchReviewers(Guid org, Guid ctx, ReviewersListDto request, CancellationToken ct);
    Task<ReglaDto> Guardar(Guid org, Guid actor, GuardarReglaDto dto, string trace, CancellationToken ct);
    Task<SolicitudDto> Crear(Guid org, Guid actor, CrearSolicitudDto dto, string trace, CancellationToken ct);
    Task<SolicitudDto> Resolver(Guid org, Guid actor, Guid id, ResolverSolicitudDto dto, bool admin, string trace, CancellationToken ct);
}
