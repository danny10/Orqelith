using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrqelithAuth.Modules.Modulos;
using OrqelithAuth.Modules.Modulos.Dto;
using OrqelithAuth.Modules.Modulos.Services;
using Moq;
using OrqelithCommon.Constants;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class ModuleCatalogTests
{
    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOrqelithJwt(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "test",
            ["Jwt:Audience"] = "test",
            ["Jwt:Key"] = new string('k', 40)
        }).Build());
        return services.BuildServiceProvider();
    }

    private static ModulosController Controller(ServiceProvider provider, string role, bool tenant,
        bool mfa, bool limited, params string[] permissions) => ControllerWithState(provider, role, tenant, mfa, limited, null, permissions);

    private static ModulosController ControllerWithState(ServiceProvider provider, string role, bool tenant,
        bool mfa, bool limited, ModuleAdmissionState? state, params string[] permissions)
    {
        var claims = new List<Claim> {
new(ClaimTypes.Role, role),
new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
new("ctx", Guid.NewGuid().ToString())
};
        if (tenant)
            claims.Add(new("org_id", Guid.NewGuid().ToString()));
        if (mfa)
        {
            claims.Add(new("amr", "mfa"));
            claims.Add(new("mfa_ts", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString()));
        }
        if (limited)
            claims.Add(new(PasswordChangeRestriction.Claim, "true"));
        claims.AddRange(permissions.Select(p => new Claim(Permissions.ClaimType, p)));
        var configuration = new Mock<IModuleConfiguration>();
        IReadOnlyDictionary<string, ModuleAdmissionState> states = state is null
            ? new Dictionary<string, ModuleAdmissionState>()
            : new Dictionary<string, ModuleAdmissionState>
            {
                [BusinessModules.Cobros] = state,
                [BusinessModules.Flujos] = state
            };
        configuration.Setup(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>(), It.IsAny<string?>()))
            .Returns((Guid organization, CancellationToken ct, string? code) =>
                Task.FromResult<IReadOnlyDictionary<string, ModuleAdmissionState>>(
                    code is null ? states : states.Where(pair => pair.Key == code)
                        .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal)));
        return new ModulosController(provider.GetRequiredService<IAuthorizationService>(), configuration.Object, new ModuleCatalogService(provider.GetRequiredService<IAuthorizationService>(), configuration.Object))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) } }
        };
    }

    private static async Task<ModulosContextoDto> Read(ModulosController controller) =>
        Assert.IsType<ModulosContextoDto>(Assert.IsType<OkObjectResult>((await controller.Actual()).Result).Value);

    [Fact]
    public async Task CompanyAdmin_SeesFiveImplementedCapabilitiesAndPlannedDomains()
    {
        using var provider = BuildProvider();
        var controller = Controller(provider, Roles.AdministradorEmpresa, true, false, false, Permissions.BusinessPermissions);
        var result = await Read(controller);
        Assert.True(result.PuedeVerPlanificacion);
        Assert.Equal(13, result.Modulos.Select(m => m.Dominio).Distinct().Count());
        Assert.Equal(result.Modulos.Count, result.Modulos.Select(m => m.Codigo).Distinct().Count());
        Assert.Equal(5, result.Modulos.Count(m => m.Estado == "backend_disponible"));
        Assert.All(result.Modulos.Where(m => m.Estado == "planificado"), m =>
        {
            Assert.False(m.PuedeConsultar);
            Assert.False(m.PuedeModificar);
        });
        Assert.Equal(controller.User.FindFirst("org_id")!.Value, result.OrganizacionId.ToString());
        Assert.Equal(controller.User.FindFirst("ctx")!.Value, result.ContextoId.ToString());
    }

    [Fact]
    public async Task Operator_OnlySeesAuthorizedCapabilities()
    {
        using var provider = BuildProvider();
        var result = await Read(Controller(provider, Roles.Operador, true, false, false, Permissions.CobrosWrite));
        Assert.False(result.PuedeVerPlanificacion);
        var module = Assert.Single(result.Modulos);
        Assert.Equal("cobros", module.Codigo);
        Assert.False(module.PuedeConsultar);
        Assert.True(module.PuedeModificar);
    }

    [Fact]
    public async Task GlobalWithoutMfa_DoesNotReceiveCapabilitiesOrRoadmap()
    {
        using var provider = BuildProvider();
        var result = await Read(Controller(provider, Roles.AdministradorGlobal, true, false, false, Permissions.GlobalPermissions));
        Assert.False(result.PuedeVerPlanificacion);
        Assert.Empty(result.Modulos);
    }

    [Fact]
    public async Task Consulta_OnlyReceivesReadPermissions()
    {
        using var provider = BuildProvider();
        var result = await Read(Controller(provider, Roles.Consulta, true, false, false, Permissions.ConsultaAllowlist));
        Assert.False(result.PuedeVerPlanificacion);
        Assert.Equal(new[] { Permissions.CobrosRead, Permissions.PagosRead },
            Permissions.ConsultaAllowlist.OrderBy(permission => permission, StringComparer.Ordinal).ToArray());
        Assert.Equal(new[] { "cobros", "pagos" },
            result.Modulos.Select(module => module.Codigo).OrderBy(code => code, StringComparer.Ordinal).ToArray());
        Assert.DoesNotContain(result.Modulos, module => module.Codigo == "clientes");
        Assert.All(result.Modulos, m =>
        {
            Assert.True(m.PuedeConsultar);
            Assert.False(m.PuedeModificar);
        });
    }

    [Fact]
    public async Task NoPermission_DoesNotGrantAccessByRoleAlone()
    {
        using var provider = BuildProvider();
        var result = await Read(Controller(provider, Roles.Operador, true, false, false));
        Assert.Empty(result.Modulos);
        Assert.False(result.PuedeVerPlanificacion);
    }

    [Fact]
    public async Task MissingContext_IsForbidden()
    {
        using var provider = BuildProvider();
        var controller = Controller(provider, Roles.Operador, true, false, false, Permissions.CobrosRead);
        var identity = (ClaimsIdentity)controller.User.Identity!;
        identity.RemoveClaim(identity.FindFirst("ctx")!);
        Assert.IsType<ForbidResult>((await controller.Actual()).Result);
    }

    [Fact]
    public async Task GlobalWithMfa_UsesExistingPolicies()
    {
        using var provider = BuildProvider();
        var result = await Read(Controller(provider, Roles.AdministradorGlobal, true, true, false, Permissions.GlobalPermissions));
        Assert.True(result.PuedeVerPlanificacion);
        Assert.Equal(5, result.Modulos.Count(m => m.PuedeConsultar && m.PuedeModificar));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task MissingTenantOrLimitedSession_IsForbidden(bool tenant, bool limited)
    {
        using var provider = BuildProvider();
        var result = await Controller(provider, Roles.AdministradorEmpresa, tenant, false, limited, Permissions.BusinessPermissions).Actual();
        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task PausedModule_PreservesPermissionsButRejectsNewAdmission()
    {
        using var provider = BuildProvider();
        var version = Guid.NewGuid();
        var controller = ControllerWithState(provider, Roles.AdministradorEmpresa, true, false, false,
            new ModuleAdmissionState(false, version), Permissions.BusinessPermissions);
        var result = await Read(controller);
        Assert.True(result.PuedeConfigurar);
        var cobros = Assert.Single(result.Modulos, m => m.Codigo == BusinessModules.Cobros);
        Assert.True(cobros.PuedeConsultar && cobros.PuedeModificar);
        Assert.False(cobros.AdmiteAltas);
        Assert.False(cobros.Acciones.Single(a => a.Codigo == "crear").Disponible);
        Assert.True(cobros.Acciones.Single(a => a.Codigo == "modificar").Disponible);
        var workflows = Assert.Single(result.Modulos, m => m.Codigo == BusinessModules.Flujos);
        Assert.True(workflows.AdmiteConfiguracion);
        Assert.False(workflows.AdmiteAltas);
        Assert.True(workflows.Acciones.Single(a => a.Codigo == "solicitar").Autorizada);
        Assert.False(workflows.Acciones.Single(a => a.Codigo == "solicitar").Disponible);
        Assert.True(workflows.Acciones.Single(a => a.Codigo == "resolver").Disponible);
        Assert.IsType<ConflictObjectResult>(await controller.Admission(BusinessModules.Flujos, default));
        Assert.Equal(new[] { BusinessModules.Clientes }, cobros.Dependencias);
        Assert.Equal(new[] { BusinessModules.Cobros }, result.Modulos.Single(m => m.Codigo == BusinessModules.Pagos).Dependencias);
        Assert.Equal(version, cobros.Version);
        Assert.IsType<ConflictObjectResult>(await controller.Admission(BusinessModules.Cobros, default));
        Assert.IsType<NoContentResult>(await controller.Admission(BusinessModules.Clientes, default));
        Assert.IsType<NotFoundResult>(await controller.Admission(BusinessModules.Pagos, default));
    }

    [Fact]
    public async Task Operator_CannotChangeConfigurationOrAdmitWithoutWritePermission()
    {
        using var provider = BuildProvider();
        var controller = Controller(provider, Roles.Operador, true, false, false, Permissions.CobrosRead);
        var result = await Read(controller);
        Assert.False(result.PuedeConfigurar);
        Assert.IsType<ForbidResult>(await controller.Admission(BusinessModules.Cobros, default));
        Assert.IsType<ForbidResult>(await controller.SetAdmission(BusinessModules.Cobros,
            new(result.OrganizacionId, result.ContextoId, false, null, "Prueba control"), default));
    }

    [Fact]
    public async Task GranularCreateGrant_AdmitsCreateButDoesNotGrantUpdate()
    {
        using var provider = BuildProvider();
        var controller = Controller(provider, Roles.Operador, true, false, false, Permissions.CobrosCreate);
        var result = await Read(controller);
        var module = Assert.Single(result.Modulos);
        Assert.Equal(BusinessModules.Cobros, module.Codigo);
        Assert.True(module.PuedeModificar);
        Assert.False(module.PuedeConsultar);
        Assert.True(module.Acciones.Single(a => a.Codigo == "crear").Autorizada);
        Assert.False(module.Acciones.Single(a => a.Codigo == "modificar").Autorizada);
        Assert.True(module.Acciones.Single(a => a.Codigo == "crear").Disponible);
        Assert.False(module.Acciones.Single(a => a.Codigo == "modificar").Disponible);
        Assert.IsType<NoContentResult>(await controller.Admission(BusinessModules.Cobros, default));
        var updateOnly = Controller(provider, Roles.Operador, true, false, false, Permissions.CobrosUpdate);
        Assert.IsType<ForbidResult>(await updateOnly.Admission(BusinessModules.Cobros, default));
    }

    [Fact]
    public async Task StaleContext_RejectsMutationEvenForAdministrator()
    {
        using var provider = BuildProvider();
        var controller = Controller(provider, Roles.AdministradorEmpresa, true, false, false, Permissions.BusinessPermissions);
        var result = await Read(controller);
        Assert.IsType<ForbidResult>(await controller.SetAdmission(BusinessModules.Cobros,
            new(result.OrganizacionId, Guid.NewGuid(), false, null, "Prueba control"), default));
        Assert.IsType<ForbidResult>(await controller.SetAdmission(BusinessModules.Cobros,
            new(Guid.NewGuid(), result.ContextoId, false, null, "Prueba control"), default));
    }
}
