using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.Users.Repository;
using OrqelithAuth.Modules.Users.Services;
using OrqelithAuth.Modules.Organizaciones.Repository;
using OrqelithAuth.Modules.Organizaciones.Services;
using OrqelithAuth.Modules.Membresias.Repository;
using OrqelithAuth.Modules.Membresias.Services;
using OrqelithAuth.Modules.GestionUsuarios.Repository;
using OrqelithAuth.Modules.GestionUsuarios.Services;
using OrqelithAuth.Modules.Personal.Repository;
using OrqelithAuth.Modules.Personal.Services;

namespace OrqelithAuth.Tests;

internal sealed class Phase1TestServices
{
    public OrganizacionesService Organizations
    {
        get;
    }
    public MembresiasService Memberships
    {
        get;
    }
    public GestionUsuariosService Users
    {
        get;
    }
    public CuentasPersonalesService Personal
    {
        get;
    }

    public Phase1TestServices(AuthDbContext db, UserManager<Usuario> users)
    {
        var provisioning = new AccountProvisioningService(users, new AccountProvisioningRepository(db),
            Mock.Of<ISecurityEmailDelivery>(), new ConfigurationBuilder().Build(), NullLogger<AccountProvisioningService>.Instance);
        Organizations = new OrganizacionesService(new OrganizacionesRepository(db), provisioning);
        Memberships = new MembresiasService(new MembresiasRepository(db), Organizations, provisioning, users);
        Users = new GestionUsuariosService(new GestionUsuariosRepository(db), Organizations, Memberships, provisioning, users);
        Personal = new CuentasPersonalesService(new CuentasPersonalesRepository(db), provisioning, users);
    }
}
