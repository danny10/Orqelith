using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Users.Entities;

namespace OrqelithAuth.Modules.Auth.Repository;

// Extends the existing Identity store; passwords, claims, roles and lockout stay unchanged.
public sealed class ProtectedIdentityUserStore(AuthDbContext db, MfaSecretProtector protector, IdentityErrorDescriber describer)
    : UserStore<Usuario, IdentityRole<Guid>, AuthDbContext, Guid>(db, describer)
{
    public override Task SetTokenAsync(Usuario user, string loginProvider, string name, string? value, CancellationToken cancellationToken)
        => base.SetTokenAsync(user, loginProvider, name,
            value is not null && MfaSecretProtector.IsSensitive(loginProvider, name) ? protector.Protect(user.Id, name, value) : value,
            cancellationToken);
    public override async Task<string?> GetTokenAsync(Usuario user, string loginProvider, string name, CancellationToken cancellationToken)
    {
        var stored = await base.GetTokenAsync(user, loginProvider, name, cancellationToken);
        return stored is not null && MfaSecretProtector.IsSensitive(loginProvider, name) ? protector.Unprotect(user.Id, name, stored) : stored;
    }
}
