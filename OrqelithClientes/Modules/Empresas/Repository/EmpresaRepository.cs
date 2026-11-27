using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrqelithClientes.Core;
using OrqelithClientes.Modules.Empresas.Entities;
using OrqelithClientes.Modules.Empresas.Dto;
using OrqelithCommon.Dto;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Empresas.Repository;

public sealed class EmpresaRepository : IEmpresaRepository
{
    private readonly ClientesDbContext _db;
    public EmpresaRepository(ClientesDbContext db) => _db = db;

    public Task<bool> ExistsDocumentoAsync(string tipoDocumento, string numeroDocumento, Guid propietarioUsuarioId) =>
        _db.Personas.AsNoTracking().AnyAsync(p => p.PropietarioUsuarioId == propietarioUsuarioId &&
            p.TipoDocumento == tipoDocumento && p.NumeroDocumento == numeroDocumento);

    public Task<Persona?> GetPersonaJuridicaAsync(Guid personaId, Guid propietarioUsuarioId, CancellationToken cancellationToken = default) =>
        GetPersonaJuridicaAsync(personaId, propietarioUsuarioId, false, cancellationToken);

    public Task<Persona?> GetPersonaJuridicaAsync(Guid personaId, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default) =>
        _db.Personas.FirstOrDefaultAsync(p => p.Id == personaId &&
            (esAdministrador || p.PropietarioUsuarioId == propietarioUsuarioId) &&
            p.TipoPersona == TipoPersona.Juridica, cancellationToken);

    public Task<Empresa?> GetDetalleAsync(Guid personaId, Guid propietarioUsuarioId, CancellationToken cancellationToken = default) =>
        GetDetalleAsync(personaId, propietarioUsuarioId, false, cancellationToken);

    public Task<Empresa?> GetDetalleAsync(Guid personaId, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default) =>
        _db.Empresas.FirstOrDefaultAsync(e => e.PersonaId == personaId &&
            (esAdministrador || e.Persona.PropietarioUsuarioId == propietarioUsuarioId), cancellationToken);

    public Task<IReadOnlyList<Persona>> ListPersonasJuridicasAsync(Guid propietarioUsuarioId, CancellationToken cancellationToken = default) =>
        ListPersonasJuridicasAsync(propietarioUsuarioId, false, cancellationToken);

    public async Task<IReadOnlyList<Persona>> ListPersonasJuridicasAsync(Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default) =>
        await _db.Personas.AsNoTracking()
            .Where(p => (esAdministrador || p.PropietarioUsuarioId == propietarioUsuarioId) &&
                p.TipoPersona == TipoPersona.Juridica)
            .OrderByDescending(p => p.FechaCreacionUtc).Take(100).ToListAsync(cancellationToken);

    public async Task<(int Total, IReadOnlyList<Persona> Registros)> PagePersonasJuridicasAsync(
        EmpresasListRequestDto request, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        var (campo, asc) = ListRules.Validate(request, "fechacreacionutc",
            "fechaCreacionUtc", "razonSocial", "numeroDocumento", "email", "activo");
        var texto = ListRules.Text(request.Texto);
        var doc = ListRules.Text(request.NumeroDocumento, 30);
        var tipoDoc = ListRules.Text(request.TipoDocumento, 15);
        var email = ListRules.Text(request.Email, 256);
        var query = _db.Personas.AsNoTracking().Where(p =>
            (esAdministrador || p.PropietarioUsuarioId == propietarioUsuarioId) &&
            p.TipoPersona == TipoPersona.Juridica &&
            (!request.Activo.HasValue || p.Activo == request.Activo.Value));
        if (texto is not null)
            query = query.Where(p =>
            (p.RazonSocial != null && p.RazonSocial.Contains(texto)) || p.NumeroDocumento.Contains(texto));
        if (doc is not null)
            query = query.Where(p => p.NumeroDocumento.Contains(doc));
        if (tipoDoc is not null)
            query = query.Where(p => p.TipoDocumento == tipoDoc);
        if (email is not null)
            query = query.Where(p => p.Email.Contains(email));
        var total = await query.CountAsync(cancellationToken);
        var ordered = campo switch
        {
            "razonsocial" => asc ? query.OrderBy(p => p.RazonSocial) : query.OrderByDescending(p => p.RazonSocial),
            "numerodocumento" => asc ? query.OrderBy(p => p.NumeroDocumento) : query.OrderByDescending(p => p.NumeroDocumento),
            "email" => asc ? query.OrderBy(p => p.Email) : query.OrderByDescending(p => p.Email),
            "activo" => asc ? query.OrderBy(p => p.Activo) : query.OrderByDescending(p => p.Activo),
            _ => asc ? query.OrderBy(p => p.FechaCreacionUtc) : query.OrderByDescending(p => p.FechaCreacionUtc)
        };
        var items = await (asc ? ordered.ThenBy(p => p.Id) : ordered.ThenByDescending(p => p.Id))
            .Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina).ToListAsync(cancellationToken);
        return (total, items);
    }

    public Task<IReadOnlyList<Empresa>> ListDetallesAsync(IReadOnlyList<Guid> personaIds, Guid propietarioUsuarioId, CancellationToken cancellationToken = default) =>
        ListDetallesAsync(personaIds, propietarioUsuarioId, false, cancellationToken);

    public async Task<IReadOnlyList<Empresa>> ListDetallesAsync(IReadOnlyList<Guid> personaIds, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        var ids = personaIds.ToArray();
        return await _db.Empresas.AsNoTracking()
            .Where(e => ids.Contains(e.PersonaId) &&
                (esAdministrador || e.Persona.PropietarioUsuarioId == propietarioUsuarioId))
            .ToListAsync(cancellationToken);
    }

    public void AddEmpresaNueva(Persona persona, Empresa empresa)
    {
        _db.Personas.Add(persona);
        _db.Empresas.Add(empresa);
    }

    public void AddDetalle(Empresa empresa) => _db.Empresas.Add(empresa);
    public async Task SaveChangesAsync() => await _db.SaveChangesAsync();
}
