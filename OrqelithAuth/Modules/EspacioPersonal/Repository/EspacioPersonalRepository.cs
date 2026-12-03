using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Personal.Dto;
using PersonalSpaceEntity = global::OrqelithAuth.Modules.Personal.Entities.EspacioPersonal;
using OrqelithCommon.Exceptions;


namespace OrqelithAuth.Modules.EspacioPersonal.Repository;

public sealed class EspacioPersonalRepository(AuthDbContext db)
{
    internal Task<bool> EnabledAsync(Guid owner, CancellationToken ct) => db.Users.AnyAsync(u => u.Id == owner && u.Activo && !u.SuspendidoPorOrganizacion && !u.CambioContrasenaPendiente && (u.EmailConfirmed || u.ActivacionAdministrativa), ct);
    internal Task<PersonalSpaceEntity?> FindAsync(Guid owner, bool tracked, CancellationToken ct) => (tracked ? db.EspaciosPersonales : db.EspaciosPersonales.AsNoTracking()).SingleOrDefaultAsync(x => x.UsuarioId == owner, ct);
    internal Task<bool> ExistsAsync(Guid owner, CancellationToken ct) => db.EspaciosPersonales.AnyAsync(x => x.UsuarioId == owner, ct);
    internal void Add(PersonalSpaceEntity row) => db.EspaciosPersonales.Add(row);
    internal Task<int> SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
