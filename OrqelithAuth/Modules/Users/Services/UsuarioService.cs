using System.Threading;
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
    public UsuarioService(IUsuarioRepository repository, UserManager<Usuario> userManager)
    {
        _repository = repository;
        _userManager = userManager;
    }
    public Task<Usuario?> FindByEmailAsync(string email) => _repository.FindByEmailAsync(email);

    public async Task<UsuarioDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var usuario = await _repository.FindByIdAsync(id) ?? throw new NotFoundException("Usuario no encontrado.");
        ct.ThrowIfCancellationRequested();
        var roles = await _userManager.GetRolesAsync(usuario);
        ct.ThrowIfCancellationRequested();
        var displayed = roles.Contains(OrqelithCommon.Constants.Roles.AdministradorGlobal)
            ? roles.ToArray() : await _repository.ActiveRolesAsync(id, ct);
        return new UsuarioDto(usuario.Id, usuario.NombreCompleto, usuario.Email ?? string.Empty, usuario.Activo, displayed, usuario.EmailConfirmed, usuario.TwoFactorEnabled, DatosPersonales.Read(usuario));
    }
}
