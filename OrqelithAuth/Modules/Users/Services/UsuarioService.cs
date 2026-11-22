using System;
using System.Linq;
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
    public UsuarioService(IUsuarioRepository repository, UserManager<Usuario> userManager)
    {
        _repository = repository;
        _userManager = userManager;
    }
    public async Task<UsuarioDto> GetByIdAsync(Guid id)
    {
        var usuario = await _repository.FindByIdAsync(id) ?? throw new NotFoundException("Usuario no encontrado.");
        var roles = await _userManager.GetRolesAsync(usuario);
        return new UsuarioDto(usuario.Id, usuario.NombreCompleto, usuario.Email ?? string.Empty, usuario.Activo, roles.ToArray());
    }
}
