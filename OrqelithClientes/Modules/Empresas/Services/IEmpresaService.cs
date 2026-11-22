using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using OrqelithClientes.Modules.Empresas.Dto;

namespace OrqelithClientes.Modules.Empresas.Services;

public interface IEmpresaService
{
    Task<EmpresaResponseDto> CreateAsync(CrearEmpresaDto dto, Guid propietarioUsuarioId);
    Task<EmpresaResponseDto> GetByIdAsync(Guid id, Guid propietarioUsuarioId);
    Task<IReadOnlyList<EmpresaResponseDto>> ListAsync(Guid propietarioUsuarioId);
    Task<EmpresaResponseDto> UpdateAsync(Guid id, ActualizarEmpresaDto dto, Guid propietarioUsuarioId);

    Task<EmpresaResponseDto> GetByIdAsync(Guid id, Guid propietarioUsuarioId, bool esAdministrador);
    Task<IReadOnlyList<EmpresaResponseDto>> ListAsync(Guid propietarioUsuarioId, bool esAdministrador);
    Task<EmpresaResponseDto> UpdateAsync(Guid id, ActualizarEmpresaDto dto, Guid propietarioUsuarioId, bool esAdministrador);
    Task<OrqelithCommon.Dto.PagedResponseDto<EmpresaResponseDto>> PageAsync(EmpresasListRequestDto request, Guid propietarioUsuarioId, bool esAdministrador);
}
