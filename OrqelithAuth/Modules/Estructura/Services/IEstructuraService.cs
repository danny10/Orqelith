using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Estructura.Dto;

namespace OrqelithAuth.Modules.Estructura.Services;

public interface IEstructuraService
{
    Task<UnidadesContextoDto> Listar(Guid organizacion, Guid contexto, string tipo, int pagina, CancellationToken ct, int size = 50, Guid? id = null, string? busqueda = null, bool? active = null, bool paginated = true);
    Task<IReadOnlyList<UnidadDto>> GetAsync(Guid organizacion, Guid contexto, UnitsListDto request, CancellationToken ct);
    Task<UnidadDto> Crear(Guid organizacion, Guid actor, CrearUnidadDto dto, string trace, CancellationToken ct);
    Task<UnidadDto> Actualizar(Guid organizacion, Guid actor, Guid id, ActualizarUnidadDto dto, string trace, CancellationToken ct);
}
