using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Estructura.Dto;
using OrqelithAuth.Modules.Estructura.Entities;
using OrqelithCommon.Exceptions;


namespace OrqelithAuth.Modules.Estructura.Repository;

public sealed class EstructuraRepository(AuthDbContext db)
{
    internal Task<bool> ActiveAsync(Guid org, CancellationToken ct) => db.Organizaciones.AnyAsync(o => o.Id == org && o.Activa, ct);
    private IQueryable<UnidadOrganizacional> Query(Guid org, string? tipo, Guid? id) => db.UnidadesOrganizacionales.AsNoTracking().Where(u => u.OrganizacionId == org && (tipo == null || u.Tipo == tipo) && (!id.HasValue || u.Id == id.Value));
    internal async Task<(int Total, List<UnidadOrganizacional> Items)> PageAsync(Guid org, string tipo, int pagina, int size, CancellationToken ct, Guid? id = null, string? term = null, bool? active = null, bool paginated = true)
    {
        var query = Query(org, tipo, id);
        if (term is not null)
            query = query.Where(u => u.Codigo.Contains(term) || u.Nombre.Contains(term));
        if (active.HasValue)
            query = query.Where(u => u.Activa == active.Value);
        var total = paginated ? await query.CountAsync(ct) : 0;
        var ordered = query.OrderBy(u => u.Codigo).ThenBy(u => u.Id);
        var window = paginated ? ordered.Skip((pagina - 1) * size).Take(size + 1) : ordered.Take(size);
        var items = await window.ToListAsync(ct);
        return (paginated ? total : items.Count, items);
    }
    internal Task<UnidadOrganizacional?> FindTrackedAsync(Guid org, Guid id, CancellationToken ct) => db.UnidadesOrganizacionales.SingleOrDefaultAsync(u => u.Id == id && u.OrganizacionId == org, ct);
    internal void Add(UnidadOrganizacional row) => db.UnidadesOrganizacionales.Add(row);
    internal void AddAudit(AuditEvent audit) => db.EventosAuditoria.Add(audit);
    internal Task<int> SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
