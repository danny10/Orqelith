using System.Threading;
using System;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Users.Dto;

namespace OrqelithAuth.Modules.Users.Services;

public interface IUsuarioService
{
    Task<OrqelithAuth.Modules.Users.Entities.Usuario?> FindByEmailAsync(string email);
    Task<UsuarioDto> GetByIdAsync(Guid id, CancellationToken ct = default);
}
