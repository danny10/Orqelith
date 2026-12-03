using OrqelithCommon.Helpers;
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
using OrqelithClientes.Modules.Personas.Mapper;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Empresas.Repository;

public sealed class EmpresaRepository : IEmpresaRepository
{
    private readonly ClientesDbContext _db;
    public EmpresaRepository(ClientesDbContext db) => _db = db;

    public Task<bool> ExistsDocumentoAsync(string tipoDocumento, string numeroDocumento, Guid propietarioUsuarioId)
    {
        var type = DocumentIdentity.NormalizeType(tipoDocumento);
        var key = DocumentIdentity.ComparisonKey(type, numeroDocumento);
        // Preserve owner-scoped preflight; database uniqueness protects all owners within the tenant.
        return _db.Personas.AsNoTracking().AnyAsync(p =>
            p.PropietarioUsuarioId == propietarioUsuarioId && p.TipoDocumento == type && EF.Property<string>(p, DocumentIdentity.KeyProperty) == key);
    }


    // One bounded unpaged query; tracked reads are reserved for the update operation.
    public async Task<IReadOnlyList<Persona>> GetAsync(EmpresasListRequestDto request, Guid propietarioUsuarioId,
        bool esAdministrador, bool tracked = false, CancellationToken cancellationToken = default)
    {
        if (tracked && !request.Id.HasValue)
            throw new OrqelithCommon.Exceptions.BusinessException("La actualización requiere un identificador.");
        var query = OrderedQuery(request, propietarioUsuarioId, esAdministrador, tracked);
        return await query.Take(PageBounds.MaximumSize).ToListAsync(cancellationToken);
    }

    public async Task<(int Total, IReadOnlyList<Persona> Registros)> PageAsync(
        EmpresasListRequestDto request, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        PageBounds.Validate(request.Pagina, request.TamanoPagina);
        var query = OrderedQuery(request, propietarioUsuarioId, esAdministrador, false);
        var window = OrderedQueryPage.SelectPage(query, request.Pagina, request.TamanoPagina);
        var total = await query.CountAsync(cancellationToken);
        return (total, await window.ToListAsync(cancellationToken));
    }

    private IOrderedQueryable<Persona> OrderedQuery(EmpresasListRequestDto request, Guid propietarioUsuarioId,
        bool esAdministrador, bool tracked)
    {
        var (campo, asc) = ListRules.ValidateSort(request, "fechacreacionutc",
            "fechaCreacionUtc", "razonSocial", "numeroDocumento", "email", "activo");
        var query = FilteredCompanies(request, propietarioUsuarioId, esAdministrador, tracked);
        var ordered = campo switch
        {
            "razonsocial" => asc ? query.OrderBy(p => p.RazonSocial) : query.OrderByDescending(p => p.RazonSocial),
            "numerodocumento" => asc ? query.OrderBy(p => p.NumeroDocumento) : query.OrderByDescending(p => p.NumeroDocumento),
            "email" => asc ? query.OrderBy(p => p.Email) : query.OrderByDescending(p => p.Email),
            "activo" => asc ? query.OrderBy(p => p.Activo) : query.OrderByDescending(p => p.Activo),
            _ => asc ? query.OrderBy(p => p.FechaCreacionUtc) : query.OrderByDescending(p => p.FechaCreacionUtc)
        };
        return asc ? ordered.ThenBy(p => p.Id) : ordered.ThenByDescending(p => p.Id);
    }

    private IQueryable<Persona> LegalPersons(Guid propietarioUsuarioId, bool esAdministrador) =>
        _db.Personas.Where(p => (esAdministrador || p.PropietarioUsuarioId == propietarioUsuarioId) &&
            p.TipoPersona == TipoPersona.Juridica);

    private IQueryable<Persona> FilteredCompanies(EmpresasListRequestDto request, Guid propietarioUsuarioId, bool esAdministrador, bool tracked)
    {
        var texto = ListRules.Text(request.Texto);
        var doc = ListRules.Text(request.NumeroDocumento, 30);
        var tipoDoc = ListRules.Text(request.TipoDocumento, 15);
        var email = ListRules.Text(request.Email, 256);
        var scope = LegalPersons(propietarioUsuarioId, esAdministrador);
        var query = (tracked ? scope.AsTracking() : scope.AsNoTracking()).Where(p => (!request.Id.HasValue || p.Id == request.Id.Value) &&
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
        return query;
    }

    public async Task<IReadOnlyList<Empresa>> GetDetailsAsync(IReadOnlyList<Guid> personaIds,
        Guid propietarioUsuarioId, bool esAdministrador, bool tracked = false,
        CancellationToken cancellationToken = default)
    {
        if (personaIds.Count == 0)
            return Array.Empty<Empresa>();
        var ids = personaIds.ToArray();
        var query = tracked ? _db.Empresas.AsTracking() : _db.Empresas.AsNoTracking();
        return await query.Where(e => ids.Contains(e.PersonaId) &&
            (esAdministrador || e.Persona.PropietarioUsuarioId == propietarioUsuarioId) &&
            e.Persona.TipoPersona == TipoPersona.Juridica).ToListAsync(cancellationToken);
    }

    public void AddEmpresaNueva(Persona persona, Empresa empresa)
    {
        _db.Personas.Add(persona);
        _db.Empresas.Add(empresa);
    }

    public void AddDetalle(Empresa empresa) => _db.Empresas.Add(empresa);
    public Task<int> SaveChangesAsync() => _db.SaveChangesAsync();
}
