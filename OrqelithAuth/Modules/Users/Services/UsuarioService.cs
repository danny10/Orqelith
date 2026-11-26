using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.Users.Repository;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.Users.Services;

public sealed class UsuarioService : IUsuarioService
{
    private readonly IUsuarioRepository _repository;
    private readonly UserManager<Usuario> _userManager;
    private readonly AuthDbContext? _db;
    public UsuarioService(IUsuarioRepository repository, UserManager<Usuario> userManager, AuthDbContext? db = null)
    {
        _repository = repository;
        _userManager = userManager;
        _db = db;
    }
    public async Task<UsuarioDto> GetByIdAsync(Guid id)
    {
        var usuario = await _repository.FindByIdAsync(id) ?? throw new NotFoundException("Usuario no encontrado.");
        var roles = await _userManager.GetRolesAsync(usuario);
        var displayed = _db is null || roles.Contains(OrqelithCommon.Constants.Roles.AdministradorGlobal)
            ? roles.ToArray() : await _db.Membresias.Where(m => m.UsuarioId == id && m.Activa && m.Organizacion.Activa)
                .Select(m => m.Rol).Distinct().ToArrayAsync();
        return new UsuarioDto(usuario.Id, usuario.NombreCompleto, usuario.Email ?? string.Empty, usuario.Activo, displayed, usuario.EmailConfirmed, usuario.TwoFactorEnabled, DatosPersonales.Read(usuario));
    }
}
