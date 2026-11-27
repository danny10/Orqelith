using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrqelithClientes.Core;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithCommon.Dto;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Personas.Repository;

public sealed class PersonaRepository : IPersonaRepository
{
    private readonly ClientesDbContext _db;
    public PersonaRepository(ClientesDbContext db) => _db = db;

    // El filtro se ejecuta en SQL también en escrituras para evitar IDOR.
    public Task<Persona?> GetByIdAsync(Guid id, Guid propietarioUsuarioId, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, propietarioUsuarioId, false, cancellationToken);

    public Task<Persona?> GetByIdAsync(Guid id, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default) =>
        _db.Personas.FirstOrDefaultAsync(x => x.Id == id &&
            (esAdministrador || x.PropietarioUsuarioId == propietarioUsuarioId), cancellationToken);

    public Task<Persona?> GetByDocumentoAsync(string tipoDocumento, string numeroDocumento, Guid propietarioUsuarioId) =>
        _db.Personas.AsNoTracking().FirstOrDefaultAsync(x => x.PropietarioUsuarioId == propietarioUsuarioId &&
            x.TipoDocumento == tipoDocumento && x.NumeroDocumento == numeroDocumento);

    public Task<IReadOnlyList<Persona>> ListAsync(TipoPersona? tipo, Guid propietarioUsuarioId, CancellationToken cancellationToken = default) =>
        ListAsync(tipo, propietarioUsuarioId, false, cancellationToken);

    public async Task<IReadOnlyList<Persona>> ListAsync(TipoPersona? tipo, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default) =>
        await _db.Personas.AsNoTracking()
            .Where(x => (esAdministrador || x.PropietarioUsuarioId == propietarioUsuarioId) &&
                (tipo == null || x.TipoPersona == tipo))
            .OrderByDescending(x => x.FechaCreacionUtc).Take(100).ToListAsync(cancellationToken);

    public async Task<(int Total, IReadOnlyList<Persona> Registros)> PageAsync(
        PersonasListRequestDto request, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        var (campo, asc) = ListRules.Validate(request, "fechacreacionutc",
            "fechaCreacionUtc", "nombres", "numeroDocumento", "email", "activo");
        var texto = ListRules.Text(request.Texto);
        var doc = ListRules.Text(request.NumeroDocumento, 30);
        var tipoDoc = ListRules.Text(request.TipoDocumento, 15);
        var email = ListRules.Text(request.Email, 256);
        var query = _db.Personas.AsNoTracking().Where(x =>
            (esAdministrador || x.PropietarioUsuarioId == propietarioUsuarioId) &&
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
        var total = await query.CountAsync(cancellationToken);
        var ordered = campo switch
        {
            "nombres" => asc ? query.OrderBy(x => x.Nombres) : query.OrderByDescending(x => x.Nombres),
            "numerodocumento" => asc ? query.OrderBy(x => x.NumeroDocumento) : query.OrderByDescending(x => x.NumeroDocumento),
            "email" => asc ? query.OrderBy(x => x.Email) : query.OrderByDescending(x => x.Email),
            "activo" => asc ? query.OrderBy(x => x.Activo) : query.OrderByDescending(x => x.Activo),
            _ => asc ? query.OrderBy(x => x.FechaCreacionUtc) : query.OrderByDescending(x => x.FechaCreacionUtc)
        };
        var items = await (asc ? ordered.ThenBy(x => x.Id) : ordered.ThenByDescending(x => x.Id))
            .Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina).ToListAsync(cancellationToken);
        return (total, items);
    }

    public async Task AddAsync(Persona persona) => await _db.Personas.AddAsync(persona);
    public async Task SaveChangesAsync() => await _db.SaveChangesAsync();
}
