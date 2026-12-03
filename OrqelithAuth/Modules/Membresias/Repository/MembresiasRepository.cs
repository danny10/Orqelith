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

namespace OrqelithAuth.Modules.Membresias.Repository;

public sealed class MembresiasRepository(AuthDbContext db, TimeProvider? clock = null)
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

    public async Task<PagedResponseDto<MiembroItem>> Members(Guid org, MiembrosListRequestDto request, CancellationToken ct, bool paginated = true)
    {
        if (paginated)
            PageBounds.Validate(request.Pagina, request.TamanoPagina);
        var (sort, asc) = ListRules.ValidateSort(request, "nombre", "nombre", "email", "rol", "activa");
        var text = ListRules.Text(request.Busqueda, 256);
        var role = ListRules.Text(request.Rol, 40);
        var query = db.Membresias.AsNoTracking().Where(m => m.OrganizacionId == org);
        if (request.UsuarioId.HasValue)
            query = query.Where(m => m.UsuarioId == request.UsuarioId.Value);
        if (text != null)
            query = query.Where(m => m.Usuario.NombreCompleto.Contains(text) || (m.Usuario.Email != null && m.Usuario.Email.Contains(text)));
        if (role != null)
            query = query.Where(m => m.Rol == role);
        if (request.Activa.HasValue)
            query = query.Where(m => (m.Activa && m.Organizacion.Activa) == request.Activa.Value);
        var total = paginated ? await query.CountAsync(ct) : 0;
        var ordered = sort switch
        {
            "email" => asc ? query.OrderBy(m => m.Usuario.Email) : query.OrderByDescending(m => m.Usuario.Email),
            "rol" => asc ? query.OrderBy(m => m.Rol) : query.OrderByDescending(m => m.Rol),
            "activa" => asc ? query.OrderBy(m => m.Activa && m.Organizacion.Activa) : query.OrderByDescending(m => m.Activa && m.Organizacion.Activa),
            _ => asc ? query.OrderBy(m => m.Usuario.NombreCompleto) : query.OrderByDescending(m => m.Usuario.NombreCompleto)
        };
        var sorted = ordered.ThenBy(m => m.UsuarioId);
        var window = paginated ? sorted.Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina) : sorted.Take(PageBounds.MaximumSize);
        var items = await window
            .Select(m => new MiembroItem(m.UsuarioId, m.Usuario.NombreCompleto, m.Usuario.Email, m.Rol, m.Permisos, m.Activa, m.Usuario.Activo, m.Usuario.EmailConfirmed, m.Organizacion.Activa, m.RowVersion)).ToListAsync(ct);
        return PagedResponseDto<MiembroItem>.Create(paginated ? request.Pagina : 1, paginated ? request.TamanoPagina : PageBounds.MaximumSize, paginated ? total : items.Count, items);
    }
    internal Task<bool> ExistsAsync(Guid org, Guid userId, CancellationToken ct) => db.Membresias.AnyAsync(m => m.UsuarioId == userId && m.OrganizacionId == org, ct);
    internal void Add(Membresia m) => db.Membresias.Add(m);
    internal Task<Membresia?> FindAsync(Guid org, Guid userId, CancellationToken ct, bool onlyActive = false) => db.Membresias.Include(x => x.Usuario).SingleOrDefaultAsync(x => x.OrganizacionId == org && x.UsuarioId == userId && (!onlyActive || x.Activa), ct);
    internal Task<bool> OtherAdministratorAsync(Guid org, Guid userId, CancellationToken ct) => db.Membresias.AnyAsync(x => x.OrganizacionId == org && x.UsuarioId != userId && x.Activa && x.Rol == CompanyRoles.AdministradorEmpresa && x.Usuario.Activo, ct);
    internal Task<bool> HasAccessAsync(Guid userId, CancellationToken ct) => db.Membresias.AnyAsync(x => x.UsuarioId == userId && x.Activa && x.Organizacion.Activa, ct);
}
