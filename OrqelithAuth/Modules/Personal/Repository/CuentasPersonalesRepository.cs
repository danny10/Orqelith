using System;
using System.Data;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithAuth.Modules.Users.Services;
using OrqelithCommon.Constants;
using OrqelithCommon.Contracts;
using OrqelithCommon.Dto;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;

using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Storage;
using OrqelithAuth.Modules.Personal.Dto;
using CompanyRoles = OrqelithCommon.Constants.Roles;

namespace OrqelithAuth.Modules.Personal.Repository;

public sealed class CuentasPersonalesRepository(AuthDbContext db, TimeProvider? clock = null)
{
    internal Task<IDbContextTransaction> BeginAsync(CancellationToken ct) => db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
    internal Task<int> SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
    internal void AddAudit(AuditEvent audit) => db.EventosAuditoria.Add(audit);
    internal Task<int> RevokeAsync(Guid user, CancellationToken ct)
    {
        var now = (clock ?? TimeProvider.System).GetUtcNow();
        return db.RefreshTokens.Where(r => r.UsuarioId == user && r.RevocadoUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.RevocadoUtc, (DateTimeOffset?)now), ct);
    }

    public async Task<PagedResponseDto<CuentaPersonalItem>> PersonalAccounts(PersonalAccountsListDto request, CancellationToken ct, bool paginated = true)
    {
        var pagina = paginated ? request.Pagina : 1;
        var tamanoPagina = paginated ? request.TamanoPagina : PageBounds.MaximumSize;
        PageBounds.Validate(pagina, tamanoPagina);
        var search = request.Busqueda?.Trim();
        if (search?.Length > 256)
            throw new BusinessException("Búsqueda demasiado extensa.");
        var query = db.Users.AsNoTracking().Where(u => u.CuentaPersonal && (!request.UsuarioId.HasValue || u.Id == request.UsuarioId.Value) && (!request.Activo.HasValue || u.Activo == request.Activo.Value));
        if (!string.IsNullOrEmpty(search))
            query = query.Where(u => u.NombreCompleto.Contains(search) || (u.Email != null && u.Email.Contains(search)));
        var total = paginated ? await query.CountAsync(ct) : 0;
        var list = await query.OrderBy(u => u.NombreCompleto).ThenBy(u => u.Id).Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .Select(u => new CuentaPersonalItem(u.Id, u.NombreCompleto, u.Email, u.Activo, u.CambioContrasenaPendiente, u.ConcurrencyStamp)).ToListAsync(ct);
        return PagedResponseDto<CuentaPersonalItem>.Create(pagina, tamanoPagina, paginated ? total : list.Count, list);
    }
    internal Task<Usuario?> FindAsync(Guid id, CancellationToken ct) => db.Users.SingleOrDefaultAsync(u => u.Id == id && u.CuentaPersonal, ct);
    internal async Task<bool> HasCompanyContextAsync(Guid id, CancellationToken ct) => await db.Membresias.AnyAsync(m => m.UsuarioId == id, ct) || await db.UserRoles.AnyAsync(r => r.UserId == id, ct);
    internal Task LockAsync(string email) => AccountSecurityLock.AcquireAsync(db, email);
}
