using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Estructura.Dto;

namespace OrqelithAuth.Modules.Estructura.Services;

public interface IAsignacionSucursalService
{
    Task<AsignacionesSucursalDto> Listar(Guid org, Guid ctx, Guid sucursal, int pagina, CancellationToken ct, int size = 25, Guid? id = null, string? busqueda = null, bool paginated = true);
    Task<IReadOnlyList<MiembroSucursalDto>> GetAsync(Guid org, Guid ctx, Guid sucursal, AssignmentsListDto request, CancellationToken ct);
    Task<IReadOnlyList<SucursalPropiaDto>> GetOwnAsync(Guid org, Guid ctx, Guid user, AssignmentsListDto request, CancellationToken ct);
    Task Cambiar(Guid org, Guid actor, Guid sucursal, Guid usuario, CambiarAsignacionSucursalDto dto,
        string trace, CancellationToken ct);
    Task<bool> TieneAsignacionVigente(Guid org, Guid usuario, Guid sucursal, CancellationToken ct);
    Task<SucursalesPropiasDto> ListarPropias(Guid org, Guid ctx, Guid usuario, int pagina, CancellationToken ct, int size = 25, Guid? id = null, string? busqueda = null, bool paginated = true);
}
