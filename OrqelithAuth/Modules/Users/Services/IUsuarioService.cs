using System;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Users.Dto;

namespace OrqelithAuth.Modules.Users.Services;

public interface IUsuarioService
{
    Task<UsuarioDto> GetByIdAsync(Guid id);
}
