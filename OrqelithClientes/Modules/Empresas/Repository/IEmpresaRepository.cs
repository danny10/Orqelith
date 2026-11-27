using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OrqelithClientes.Modules.Empresas.Entities;
using OrqelithClientes.Modules.Empresas.Dto;
using OrqelithClientes.Modules.Personas.Entities;

namespace OrqelithClientes.Modules.Empresas.Repository;

public interface IEmpresaRepository
{
    Task<bool> ExistsDocumentoAsync(string tipoDocumento, string numeroDocumento, Guid propietarioUsuarioId);
    Task<Persona?> GetPersonaJuridicaAsync(Guid personaId, Guid propietarioUsuarioId, CancellationToken cancellationToken = default);
    Task<Empresa?> GetDetalleAsync(Guid personaId, Guid propietarioUsuarioId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Persona>> ListPersonasJuridicasAsync(Guid propietarioUsuarioId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Empresa>> ListDetallesAsync(IReadOnlyList<Guid> personaIds, Guid propietarioUsuarioId, CancellationToken cancellationToken = default);
    void AddEmpresaNueva(Persona persona, Empresa empresa);
    void AddDetalle(Empresa empresa);
    Task SaveChangesAsync();
    Task<(int Total, IReadOnlyList<Persona> Registros)> PagePersonasJuridicasAsync(EmpresasListRequestDto request, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default);

    Task<Persona?> GetPersonaJuridicaAsync(Guid personaId, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
    Task<Empresa?> GetDetalleAsync(Guid personaId, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Persona>> ListPersonasJuridicasAsync(Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Empresa>> ListDetallesAsync(IReadOnlyList<Guid> personaIds, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
}
