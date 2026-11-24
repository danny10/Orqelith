using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Moq;
using OrqelithAuth.Modules.Auth.Dto;
using OrqelithAuth.Modules.Auth.Entities;
using OrqelithAuth.Modules.Auth.Repository;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.Users.Repository;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public class AuthServiceTests
{
    private readonly Mock<IUsuarioRepository> _usuarios = new();
    private readonly Mock<IRefreshTokenRepository> _refresh = new();
    private readonly Mock<UserManager<Usuario>> _manager = new(
        Mock.Of<IUserStore<Usuario>>(), null!, null!, null!, null!, null!, null!, null!, null!);

    private AuthService SUT() => new(_manager.Object, _usuarios.Object, _refresh.Object,
        new JwtFunctions(Options.Create(new JwtOptions
        {
            Issuer = "Orqelith.Tests", Audience = "Orqelith.Tests.Api",
            Key = "ClaveLocalSoloParaPruebasDeXunit1234567890ABCDEF", AccessTokenMinutes = 30
        })));

    [Fact]
    public async Task Registro_ConEmailExistente_RetornaConflicto()
    {
        _usuarios.Setup(x => x.FindByEmailAsync("existente@test.local"))
            .ReturnsAsync(new Usuario { Id = Guid.NewGuid() });
        await Assert.ThrowsAsync<ConflictException>(() => SUT().RegisterAsync(new RegisterDto
        {
            NombreCompleto = "Persona Test", Email = " existente@test.local ", Password = "Clave#2026"
        }));
        _manager.Verify(x => x.CreateAsync(It.IsAny<Usuario>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Registro_Valido_CreaUsuarioYAsignaRolOperador()
    {
        _manager.Setup(x => x.CreateAsync(It.IsAny<Usuario>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);
        _manager.Setup(x => x.AddToRoleAsync(It.IsAny<Usuario>(), "Operador"))
            .ReturnsAsync(IdentityResult.Success);
        var resultado = await SUT().RegisterAsync(new RegisterDto
        {
            NombreCompleto = " Cliente Demo ", Email = "  DEMO@test.local ", Password = "Clave#2026"
        });
        Assert.Equal("Cliente Demo", resultado.NombreCompleto);
        Assert.Contains("Operador", resultado.Roles);
        _manager.Verify(x => x.AddToRoleAsync(It.IsAny<Usuario>(), "Operador"), Times.Once);
    }

    [Fact]
    public async Task Login_UsuarioInexistente_OInactivo_RechazaAcceso()
    {
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = "nadie@test.local", Password = "Clave#2026"
        }));
        _usuarios.Setup(x => x.FindByEmailAsync("inactivo@test.local"))
            .ReturnsAsync(new Usuario { Id = Guid.NewGuid(), Activo = false });
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = "inactivo@test.local", Password = "Clave#2026"
        }));
    }

    [Fact]
    public async Task Login_ConClaveIncorrecta_RechazaAcceso()
    {
        var usuario = new Usuario { Id = Guid.NewGuid(), Email = "u@test.local", Activo = true };
        _usuarios.Setup(x => x.FindByEmailAsync(usuario.Email!)).ReturnsAsync(usuario);
        _manager.Setup(x => x.CheckPasswordAsync(usuario, "incorrecta")).ReturnsAsync(false);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = usuario.Email!, Password = "incorrecta"
        }));
    }

    [Fact]
    public async Task Login_Valido_RetornaTokensYGuardaHashEnRepositorio()
    {
        var usuario = new Usuario { Id = Guid.NewGuid(), Email = "u@test.local", Activo = true };
        _usuarios.Setup(x => x.FindByEmailAsync(usuario.Email!)).ReturnsAsync(usuario);
        _manager.Setup(x => x.CheckPasswordAsync(usuario, "Clave#2026")).ReturnsAsync(true);
        _manager.Setup(x => x.GetRolesAsync(usuario)).ReturnsAsync(new List<string> { "Operador" });
        var resultado = await SUT().LoginAsync(new LoginDto { Email = usuario.Email!, Password = "Clave#2026" });
        Assert.False(string.IsNullOrEmpty(resultado.AccessToken));
        Assert.False(string.IsNullOrEmpty(resultado.RefreshToken));
        _refresh.Verify(x => x.AddAsync(It.Is<RefreshToken>(r => r.UsuarioId == usuario.Id &&
            r.TokenHash != resultado.RefreshToken && r.TokenHash == JwtFunctions.Hash(resultado.RefreshToken))), Times.Once);
        _refresh.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task Refresh_RevocadoOExpirado_SeRechaza()
    {
        var usuario = new Usuario { Id = Guid.NewGuid(), Activo = true };
        var expirado = new RefreshToken { Usuario = usuario, TokenHash = JwtFunctions.Hash("viejo"),
            ExpiraUtc = DateTimeOffset.UtcNow.AddDays(-1), SesionId = Guid.NewGuid() };
        _refresh.Setup(x => x.FindByHashAsync(expirado.TokenHash)).ReturnsAsync(expirado);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().RefreshAsync(new RefreshTokenDto { RefreshToken = "viejo" }));
        var revocado = new RefreshToken { Usuario = usuario, TokenHash = JwtFunctions.Hash("usado"),
            ExpiraUtc = DateTimeOffset.UtcNow.AddDays(1), RevocadoUtc = DateTimeOffset.UtcNow, SesionId = Guid.NewGuid() };
        _refresh.Setup(x => x.FindByHashAsync(revocado.TokenHash)).ReturnsAsync(revocado);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().RefreshAsync(new RefreshTokenDto { RefreshToken = "usado" }));
    }

    [Fact]
    public async Task Refresh_Valido_RotaElAnteriorYRechazaReutilizacion()
    {
        var usuario = new Usuario { Id = Guid.NewGuid(), Email = "u@test.local", Activo = true };
        var actual = new RefreshToken { Usuario = usuario, UsuarioId = usuario.Id,
            TokenHash = JwtFunctions.Hash("refresh-inicial"), ExpiraUtc = DateTimeOffset.UtcNow.AddHours(8), SesionId = Guid.NewGuid(),
            InicioSesionUtc = DateTimeOffset.UtcNow, UltimaActividadUtc = DateTimeOffset.UtcNow };
        _refresh.Setup(x => x.FindByHashAsync(actual.TokenHash)).ReturnsAsync(actual);
        _manager.Setup(x => x.GetRolesAsync(usuario)).ReturnsAsync(new List<string> { "Operador" });
        _refresh.Setup(x => x.TryRotateAsync(actual.Id, It.IsAny<RefreshToken>()))
            .Callback<Guid, RefreshToken>((_, token) => actual.RevocadoUtc = DateTimeOffset.UtcNow)
            .ReturnsAsync(true);
        var primero = await SUT().RefreshAsync(new RefreshTokenDto { RefreshToken = "refresh-inicial" });
        Assert.NotNull(actual.RevocadoUtc);
        Assert.NotEmpty(primero.AccessToken);
        Assert.NotEmpty(primero.RefreshToken);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            SUT().RefreshAsync(new RefreshTokenDto { RefreshToken = "refresh-inicial" }));
        _refresh.Verify(x => x.TryRotateAsync(actual.Id,
            It.Is<RefreshToken>(r => r.UsuarioId == usuario.Id && r.TokenHash == JwtFunctions.Hash(primero.RefreshToken))),
            Times.Once);
    }

    [Fact]
    public async Task Refresh_RechazaSiNoGanaLaRotacionAtomica()
    {
        var usuario = new Usuario { Id = Guid.NewGuid(), Activo = true };
        var actual = new RefreshToken { Usuario = usuario, UsuarioId = usuario.Id,
            TokenHash = JwtFunctions.Hash("simultaneo"), ExpiraUtc = DateTimeOffset.UtcNow.AddHours(8), SesionId = Guid.NewGuid(),
            InicioSesionUtc = DateTimeOffset.UtcNow, UltimaActividadUtc = DateTimeOffset.UtcNow };
        _refresh.Setup(x => x.FindByHashAsync(actual.TokenHash)).ReturnsAsync(actual);
        _manager.Setup(x => x.GetRolesAsync(usuario)).ReturnsAsync(new List<string> { "Operador" });
        _refresh.Setup(x => x.TryRotateAsync(actual.Id, It.IsAny<RefreshToken>())).ReturnsAsync(false);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            SUT().RefreshAsync(new RefreshTokenDto { RefreshToken = "simultaneo" }));
        _refresh.Verify(x => x.TryRotateAsync(actual.Id, It.IsAny<RefreshToken>()), Times.Once);
    }

    [Fact]
    public async Task Login_ClaveIncorrecta_IncrementaIntentosDeBloqueo()
    {
        var usuario = new Usuario { Id = Guid.NewGuid(), Email = "usuario@test.local", Activo = true };
        _usuarios.Setup(x => x.FindByEmailAsync(usuario.Email!)).ReturnsAsync(usuario);
        _manager.SetupGet(x => x.SupportsUserLockout).Returns(true);
        _manager.Setup(x => x.IsLockedOutAsync(usuario)).ReturnsAsync(false);
        _manager.Setup(x => x.CheckPasswordAsync(usuario, "incorrecta")).ReturnsAsync(false);
        _manager.Setup(x => x.AccessFailedAsync(usuario)).ReturnsAsync(IdentityResult.Success);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = usuario.Email!, Password = "incorrecta"
        }));
        _manager.Verify(x => x.AccessFailedAsync(usuario), Times.Once);
    }

    [Fact]
    public async Task Login_CuentaBloqueada_NoVerificaContrasenaNiEmiteTokens()
    {
        var usuario = new Usuario { Id = Guid.NewGuid(), Email = "bloqueado@test.local", Activo = true };
        _usuarios.Setup(x => x.FindByEmailAsync(usuario.Email!)).ReturnsAsync(usuario);
        _manager.SetupGet(x => x.SupportsUserLockout).Returns(true);
        _manager.Setup(x => x.IsLockedOutAsync(usuario)).ReturnsAsync(true);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = usuario.Email!, Password = "Clave#2026"
        }));
        _manager.Verify(x => x.CheckPasswordAsync(It.IsAny<Usuario>(), It.IsAny<string>()), Times.Never);
        _refresh.Verify(x => x.AddAsync(It.IsAny<RefreshToken>()), Times.Never);
    }

    [Fact]
    public async Task Logout_RevocaSoloSesionSolicitadaYSoloPropias()
    {
        var owner = Guid.NewGuid();
        var sid = Guid.NewGuid();
        _refresh.Setup(x => x.RevokeSessionAsync(owner, sid)).ReturnsAsync(1);
        await SUT().LogoutSessionAsync(owner, sid);
        _refresh.Verify(x => x.RevokeSessionAsync(owner, sid), Times.Once);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LogoutSessionAsync(Guid.Empty, sid));
        _refresh.Verify(x => x.RevokeAllSessionsAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task Refresh_SesionInactivaPor30Minutos_RechazaSinRotar()
    {
        var user = new Usuario { Id = Guid.NewGuid(), Activo = true };
        var token = new RefreshToken { UsuarioId = user.Id, Usuario = user, SesionId = Guid.NewGuid(),
            TokenHash = JwtFunctions.Hash("sin-actividad"),
            InicioSesionUtc = DateTimeOffset.UtcNow.AddHours(-1),
            UltimaActividadUtc = DateTimeOffset.UtcNow.AddMinutes(-31),
            ExpiraUtc = DateTimeOffset.UtcNow.AddHours(7) };
        _refresh.Setup(x => x.FindByHashAsync(token.TokenHash)).ReturnsAsync(token);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().RefreshAsync(new RefreshTokenDto
        { RefreshToken = "sin-actividad" }));
        _refresh.Verify(x => x.TryRotateAsync(It.IsAny<Guid>(), It.IsAny<RefreshToken>()), Times.Never);
    }

    [Fact]
    public async Task Refresh_SesionAbsolutaDe8Horas_RechazaSinRotar()
    {
        var user = new Usuario { Id = Guid.NewGuid(), Activo = true };
        var token = new RefreshToken { UsuarioId = user.Id, Usuario = user, SesionId = Guid.NewGuid(),
            TokenHash = JwtFunctions.Hash("mas-de-ocho-horas"),
            InicioSesionUtc = DateTimeOffset.UtcNow.AddHours(-8).AddMinutes(-1),
            UltimaActividadUtc = DateTimeOffset.UtcNow.AddMinutes(-2),
            ExpiraUtc = DateTimeOffset.UtcNow.AddHours(1) };
        _refresh.Setup(x => x.FindByHashAsync(token.TokenHash)).ReturnsAsync(token);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().RefreshAsync(new RefreshTokenDto
        { RefreshToken = "mas-de-ocho-horas" }));
        _refresh.Verify(x => x.TryRotateAsync(It.IsAny<Guid>(), It.IsAny<RefreshToken>()), Times.Never);
    }

    [Fact]
    public async Task Login_MfaActivado_SinCodigoNoEmiteSesion()
    {
        var user = new Usuario { Id = Guid.NewGuid(), Email = "mfa@test.local", Activo = true, TwoFactorEnabled = true };
        _usuarios.Setup(x => x.FindByEmailAsync(user.Email!)).ReturnsAsync(user);
        _manager.Setup(x => x.CheckPasswordAsync(user, "Clave#2026")).ReturnsAsync(true);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        { Email = user.Email!, Password = "Clave#2026", CodigoMfa = null }));
        _refresh.Verify(x => x.AddAsync(It.IsAny<RefreshToken>()), Times.Never);
    }
}
