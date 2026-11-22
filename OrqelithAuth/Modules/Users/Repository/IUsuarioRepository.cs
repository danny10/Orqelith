using System;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Users.Entities;

namespace OrqelithAuth.Modules.Users.Repository;

public interface IUsuarioRepository
{
    Task<Usuario?> FindByEmailAsync(string email);
    Task<Usuario?> FindByIdAsync(Guid id);
}
