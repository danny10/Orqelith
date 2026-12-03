using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Modulos.Entities;
using OrqelithAuth.Modules.Modulos.Dto;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;


namespace OrqelithAuth.Modules.Modulos.Repository;

public sealed class ModuleConfigurationRepository(AuthDbContext db)
{
    internal Task<List<OrganizacionModulo>> ReadAsync(Guid organization, CancellationToken ct, string? code = null) => db.ModulosOrganizacion.AsNoTracking().Where(x => x.OrganizacionId == organization && (code == null || x.ModuloCodigo == code)).ToListAsync(ct);
    internal Task<bool> ActiveAsync(Guid organization, CancellationToken ct) => db.Organizaciones.AnyAsync(x => x.Id == organization && x.Activa, ct);
    internal Task<OrganizacionModulo?> FindAsync(Guid organization, string code, CancellationToken ct) => db.ModulosOrganizacion.SingleOrDefaultAsync(x => x.OrganizacionId == organization && x.ModuloCodigo == code, ct);
    internal void Add(OrganizacionModulo row) => db.ModulosOrganizacion.Add(row);
    internal void AddAudit(AuditEvent audit) => db.EventosAuditoria.Add(audit);
    internal Task<int> SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
