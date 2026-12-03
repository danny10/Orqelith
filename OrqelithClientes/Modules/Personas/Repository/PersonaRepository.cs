using OrqelithCommon.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrqelithClientes.Core;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithClientes.Modules.Personas.Mapper;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithCommon.Dto;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Personas.Repository;

public sealed class PersonaRepository : IPersonaRepository
{
    private readonly ClientesDbContext _db;
    public PersonaRepository(ClientesDbContext db) => _db = db;

    public Task<bool> ExistsDocumentoAsync(string tipoDocumento, string numeroDocumento, Guid propietarioUsuarioId)
    {
        var type = DocumentIdentity.NormalizeType(tipoDocumento);
        var key = DocumentIdentity.ComparisonKey(type, numeroDocumento);
        // Preserve owner-scoped preflight; database uniqueness protects all owners within the tenant.
        return _db.Personas.AsNoTracking().AnyAsync(p =>
            p.PropietarioUsuarioId == propietarioUsuarioId && p.TipoDocumento == type && EF.Property<string>(p, DocumentIdentity.KeyProperty) == key);
    }

    // One bounded unpaged query; tracked reads are reserved for the update operation.
    public async Task<IReadOnlyList<Persona>> GetAsync(PersonasListRequestDto request, Guid propietarioUsuarioId,
        bool esAdministrador, bool tracked = false, CancellationToken cancellationToken = default)
    {
        if (tracked && !request.Id.HasValue)
            throw new OrqelithCommon.Exceptions.BusinessException("La actualización requiere un identificador.");
        var query = OrderedQuery(request, propietarioUsuarioId, esAdministrador, tracked);
        return await query.Take(PageBounds.MaximumSize).ToListAsync(cancellationToken);
    }

    public async Task<(int Total, IReadOnlyList<Persona> Registros)> PageAsync(
        PersonasListRequestDto request, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        PageBounds.Validate(request.Pagina, request.TamanoPagina);
        var query = OrderedQuery(request, propietarioUsuarioId, esAdministrador, false);
        var window = OrderedQueryPage.SelectPage(query, request.Pagina, request.TamanoPagina);
        var total = await query.CountAsync(cancellationToken);
        return (total, await window.ToListAsync(cancellationToken));
    }

    private IOrderedQueryable<Persona> OrderedQuery(PersonasListRequestDto request, Guid propietarioUsuarioId,
        bool esAdministrador, bool tracked)
    {
        var (campo, asc) = ListRules.ValidateSort(request, "fechacreacionutc",
            "fechaCreacionUtc", "nombres", "numeroDocumento", "email", "activo");
        var query = FilteredPersons(request, propietarioUsuarioId, esAdministrador, tracked);
        var ordered = campo switch
        {
            "nombres" => asc ? query.OrderBy(x => x.Nombres) : query.OrderByDescending(x => x.Nombres),
            "numerodocumento" => asc ? query.OrderBy(x => x.NumeroDocumento) : query.OrderByDescending(x => x.NumeroDocumento),
            "email" => asc ? query.OrderBy(x => x.Email) : query.OrderByDescending(x => x.Email),
            "activo" => asc ? query.OrderBy(x => x.Activo) : query.OrderByDescending(x => x.Activo),
            _ => asc ? query.OrderBy(x => x.FechaCreacionUtc) : query.OrderByDescending(x => x.FechaCreacionUtc)
        };
        return asc ? ordered.ThenBy(x => x.Id) : ordered.ThenByDescending(x => x.Id);
    }

    private IQueryable<Persona> OwnedPersons(Guid propietarioUsuarioId, bool esAdministrador) =>
        _db.Personas.Where(x => (esAdministrador || x.PropietarioUsuarioId == propietarioUsuarioId));

    private IQueryable<Persona> FilteredPersons(PersonasListRequestDto request, Guid propietarioUsuarioId, bool esAdministrador, bool tracked)
    {
        var texto = ListRules.Text(request.Texto);
        var doc = ListRules.Text(request.NumeroDocumento, 30);
        var tipoDoc = ListRules.Text(request.TipoDocumento, 15);
        var email = ListRules.Text(request.Email, 256);
        var scope = OwnedPersons(propietarioUsuarioId, esAdministrador);
        var query = (tracked ? scope.AsTracking() : scope.AsNoTracking()).Where(x =>
            (!request.Id.HasValue || x.Id == request.Id.Value) &&
            (!request.Tipo.HasValue || x.TipoPersona == request.Tipo.Value) &&
            (!request.Activo.HasValue || x.Activo == request.Activo.Value));
        if (texto is not null)
            query = query.Where(x =>
            (x.Nombres != null && x.Nombres.Contains(texto)) ||
            (x.Apellidos != null && x.Apellidos.Contains(texto)) ||
            (x.RazonSocial != null && x.RazonSocial.Contains(texto)) ||
            x.NumeroDocumento.Contains(texto));
        if (doc is not null)
            query = query.Where(x => x.NumeroDocumento.Contains(doc));
        if (tipoDoc is not null)
            query = query.Where(x => x.TipoDocumento == tipoDoc);
        if (email is not null)
            query = query.Where(x => x.Email.Contains(email));
        return query;
    }

    public async Task AddAsync(Persona persona) => await _db.Personas.AddAsync(persona);
    public Task<int> SaveChangesAsync() => _db.SaveChangesAsync();
}
