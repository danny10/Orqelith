using System.Threading;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using OrqelithAuth.Modules.Users.Entities;

namespace OrqelithAuth.Modules.Users.Repository;

public sealed class UsuarioRepository : IUsuarioRepository
{
    private readonly UserManager<Usuario> _userManager;
    private readonly AuthDbContext _db;
    public UsuarioRepository(UserManager<Usuario> userManager, AuthDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }
    public Task<Usuario?> FindByEmailAsync(string email) => _userManager.FindByEmailAsync(email);
    public Task<Usuario?> FindByIdAsync(Guid id) => _userManager.FindByIdAsync(id.ToString());
    public Task<string[]> ActiveRolesAsync(Guid id, CancellationToken ct = default) => _db.Membresias.AsNoTracking().Where(m => m.UsuarioId == id && m.Activa && m.Organizacion.Activa).Select(m => m.Rol).Distinct().ToArrayAsync(ct);
}
