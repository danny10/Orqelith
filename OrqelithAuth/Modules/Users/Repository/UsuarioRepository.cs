using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using OrqelithAuth.Modules.Users.Entities;

namespace OrqelithAuth.Modules.Users.Repository;

public sealed class UsuarioRepository : IUsuarioRepository
{
    private readonly UserManager<Usuario> _userManager;
    public UsuarioRepository(UserManager<Usuario> userManager) => _userManager = userManager;
    public Task<Usuario?> FindByEmailAsync(string email) => _userManager.FindByEmailAsync(email);
    public Task<Usuario?> FindByIdAsync(Guid id) => _userManager.FindByIdAsync(id.ToString());
}
