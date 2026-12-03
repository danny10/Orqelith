using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OrqelithClientes.Modules.Empresas.Dto;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithClientes.Modules.Empresas.Entities;

namespace OrqelithClientes.Modules.Empresas.Repository;

public interface IEmpresaRepository
{
    Task<bool> ExistsDocumentoAsync(string tipoDocumento, string numeroDocumento, Guid propietarioUsuarioId);
    Task<IReadOnlyList<Persona>> GetAsync(EmpresasListRequestDto request, Guid propietarioUsuarioId,
        bool esAdministrador, bool tracked = false, CancellationToken cancellationToken = default);
    Task<(int Total, IReadOnlyList<Persona> Registros)> PageAsync(EmpresasListRequestDto request, Guid propietarioUsuarioId,
        bool esAdministrador, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Empresa>> GetDetailsAsync(IReadOnlyList<Guid> personaIds, Guid propietarioUsuarioId,
        bool esAdministrador, bool tracked = false, CancellationToken cancellationToken = default);
    void AddEmpresaNueva(Persona persona, Empresa empresa);
    void AddDetalle(Empresa empresa);
    Task<int> SaveChangesAsync();
}
