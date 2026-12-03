using System;
using System.Threading;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Personal.Dto;

namespace OrqelithAuth.Modules.Personal.Services;

public interface IEspacioPersonalService
{
    Task<MiEspacioDto> Consultar(Guid owner, CancellationToken ct);
    Task<MiEspacioDto> Crear(Guid owner, CrearEspacioDto dto, CancellationToken ct);
    Task<MiEspacioDto> Actualizar(Guid owner, ActualizarEspacioDto dto, CancellationToken ct);
}
