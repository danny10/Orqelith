using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Organizaciones.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Constants;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class OrganizationSelectionTests
{
    private static ClaimsPrincipal Actor(string role, bool mfa = true)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Role, role)
        };
        if (mfa)
            claims.Add(new("amr", "mfa"));
        return new(new ClaimsIdentity(claims, "test"));
    }

    [Fact]
    public async Task ExplicitIds_RejectInvalidSelectionBeforeDatabaseAccess()
    {
        // No database provider or connection: validation must happen before touching EF.
        await using var db = new AuthDbContext(new DbContextOptionsBuilder<AuthDbContext>().Options);
        using var manager = new UserManager<Usuario>(Mock.Of<IUserStore<Usuario>>(), null!, null!, null!, null!, null!, null!, null!, null!);
        var service = new OrganizacionesService(db, manager, Mock.Of<ISecurityEmailDelivery>(), NullLogger<OrganizacionesService>.Instance);
        var actor = Actor(Roles.AdministradorGlobal);
        var id = Guid.NewGuid();
        foreach (var ids in new Guid[][] { [], [Guid.Empty], [id, id], Enumerable.Range(0, 101).Select(_ => Guid.NewGuid()).ToArray() })
            await Assert.ThrowsAsync<BusinessException>(() => service.List(new() { Ids = ids }, actor, default));
    }

    [Theory]
    [InlineData(Roles.AdministradorEmpresa, true)]
    [InlineData(Roles.Operador, true)]
    [InlineData(Roles.Consulta, true)]
    [InlineData(Roles.AdministradorGlobal, false)]
    public async Task ExplicitIds_RequiresGlobalMfaBeforeDatabaseAccess(string role, bool mfa)
    {
        await using var db = new AuthDbContext(new DbContextOptionsBuilder<AuthDbContext>().Options);
        using var manager = new UserManager<Usuario>(Mock.Of<IUserStore<Usuario>>(), null!, null!, null!, null!, null!, null!, null!, null!);
        var service = new OrganizacionesService(db, manager, Mock.Of<ISecurityEmailDelivery>(), NullLogger<OrganizacionesService>.Instance);
        await Assert.ThrowsAsync<ForbiddenAppException>(() => service.List(new() { Ids = [Guid.NewGuid()] }, Actor(role, mfa), default));
    }
}
