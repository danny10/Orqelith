using Microsoft.EntityFrameworkCore.Storage;
using OrqelithAuth.Modules.MFA.Services;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Users.Services;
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
    private sealed class FixedTestClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    }

    private readonly TimeProvider _clock = new FixedTestClock();
    private readonly Mock<IUsuarioService> _usuarios = new();
    private readonly Mock<IRefreshTokenRepository> _refresh = new();
    private readonly Mock<UserManager<Usuario>> _manager = new(
        Mock.Of<IUserStore<Usuario>>(), null!, null!, null!, null!, null!, null!, null!, null!);

    private readonly Mock<IAuthRepository> _security = new(MockBehavior.Strict);
    public AuthServiceTests()
    {
        _security.Setup(x => x.BeginAsync()).ReturnsAsync(Mock.Of<IDbContextTransaction>());
        _security.Setup(x => x.LockAccountAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
        _security.Setup(x => x.LockRefreshAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
    }

    private void AllowMembership(Usuario user)
    {
        user.ActivacionAdministrativa = true;
        _security.Setup(x => x.UserActiveAsync(user.Id, It.IsAny<System.Threading.CancellationToken>())).ReturnsAsync(user.Activo);
        _security.Setup(x => x.HasActiveMembershipAsync(user.Id, It.IsAny<System.Threading.CancellationToken>())).ReturnsAsync(true);
        _security.Setup(x => x.MembershipStatesAsync(user.Id)).ReturnsAsync(new List<MembershipState> { new(true, true) });
        _security.Setup(x => x.ActiveMembershipsAsync(user.Id, It.IsAny<System.Threading.CancellationToken>())).ReturnsAsync(new List<Membresia>
        {
            new() { UsuarioId = user.Id, OrganizacionId = Guid.NewGuid(), Activa = true, Rol = "Operador" },
            new() { UsuarioId = user.Id, OrganizacionId = Guid.NewGuid(), Activa = true, Rol = "Operador" }
        });
    }

    private AuthService SUT(JwtOptions? jwt = null) => new(_manager.Object, _usuarios.Object, _refresh.Object,
        new JwtFunctions(Options.Create(jwt ?? new JwtOptions
        {
            Issuer = "Orqelith.Tests",
            Audience = "Orqelith.Tests.Api",
            Key = "ClaveLocalSoloParaPruebasDeXunit1234567890ABCDEF",
            AccessTokenMinutes = 30
        }), _clock), _security.Object, clock: _clock);

    [Fact]
    public async Task ValidateClaims_CancelledBeforeRead_DoesNotQuerySession()
    {
        using var cancellation = new System.Threading.CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => SUT().ValidateClaimsAsync(
            Guid.NewGuid(), Guid.NewGuid(), null, Array.Empty<string>(), Array.Empty<string>(),
            false, null, Guid.NewGuid(), cancellation.Token));
        _refresh.Verify(x => x.IsSessionActiveAsync(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<System.Threading.CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ValidateClaims_ForwardsTokenToSessionRead()
    {
        using var cancellation = new System.Threading.CancellationTokenSource();
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        _refresh.Setup(x => x.IsSessionActiveAsync(userId, sessionId, cancellation.Token)).ReturnsAsync(false);
        Assert.False(await SUT().ValidateClaimsAsync(userId, sessionId, null, Array.Empty<string>(),
            Array.Empty<string>(), false, null, Guid.NewGuid(), cancellation.Token));
        _refresh.Verify(x => x.IsSessionActiveAsync(userId, sessionId, cancellation.Token), Times.Once);
    }

    [Theory]
    [InlineData("existente@test.local")]
    [InlineData("nuevo@test.local")]
    public async Task RegistroPublico_NoCreaUsuariosSinOrganizacion(string email)
    {
        await Assert.ThrowsAsync<ForbiddenAppException>(() => SUT().RegisterAsync(new RegisterDto
        {
            NombreCompleto = "Persona Test",
            Email = email,
            Password = "Clave#2026"
        }));
        _manager.Verify(x => x.CreateAsync(It.IsAny<Usuario>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Login_UsuarioInexistente_OInactivo_RechazaAcceso()
    {
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = "nadie@test.local",
            Password = "Clave#2026"
        }));
        _usuarios.Setup(x => x.FindByEmailAsync("inactivo@test.local"))
            .ReturnsAsync(new Usuario
            {
                Id = Guid.NewGuid(),
                Activo = false
            });
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = "inactivo@test.local",
            Password = "Clave#2026"
        }));
    }

    [Fact]
    public async Task Login_Inactivo_SoloInformaEstadoTrasCredencialesValidas()
    {
        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = "disabled@example.test",
            Activo = false
        };
        _usuarios.Setup(x => x.FindByEmailAsync(user.Email!)).ReturnsAsync(user);
        _manager.Setup(x => x.CheckPasswordAsync(user, "correcta")).ReturnsAsync(true);
        var invalid = await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = user.Email!,
            Password = "incorrecta"
        }));
        Assert.Null(invalid.Code);
        var disabled = await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = user.Email!,
            Password = "correcta"
        }));
        Assert.Equal("ACCOUNT_DISABLED", disabled.Code);
        user.TwoFactorEnabled = true;
        var mfa = await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = user.Email!,
            Password = "correcta"
        }));
        Assert.Equal("MFA_REQUIRED", mfa.Code);
        _manager.Setup(x => x.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, "123456")).ReturnsAsync(true);
        _manager.Setup(x => x.GetAuthenticatorKeyAsync(user)).ReturnsAsync("SYNTHETICKEY");
        _manager.Setup(x => x.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);
        var verified = await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = user.Email!,
            Password = "correcta",
            CodigoMfa = "123456"
        }));
        Assert.Equal("ACCOUNT_DISABLED", verified.Code);
    }

    [Fact]
    public async Task Login_ConClaveIncorrecta_RechazaAcceso()
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = "u@test.local",
            Activo = true
        };
        _usuarios.Setup(x => x.FindByEmailAsync(usuario.Email!)).ReturnsAsync(usuario);
        _manager.Setup(x => x.CheckPasswordAsync(usuario, "incorrecta")).ReturnsAsync(false);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = usuario.Email!,
            Password = "incorrecta"
        }));
    }

    [Fact]
    public async Task Login_Valido_RetornaTokensYGuardaHashEnRepositorio()
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = "u@test.local",
            Activo = true
        };
        _usuarios.Setup(x => x.FindByEmailAsync(usuario.Email!)).ReturnsAsync(usuario);
        _manager.Setup(x => x.CheckPasswordAsync(usuario, "Clave#2026")).ReturnsAsync(true);
        _manager.Setup(x => x.GetRolesAsync(usuario)).ReturnsAsync(new List<string> { "Operador" });
        AllowMembership(usuario);
        var resultado = await SUT().LoginAsync(new LoginDto
        {
            Email = usuario.Email!,
            Password = "Clave#2026"
        });
        Assert.False(string.IsNullOrEmpty(resultado.AccessToken));
        Assert.False(string.IsNullOrEmpty(resultado.RefreshToken));
        _refresh.Verify(x => x.AddAsync(It.Is<RefreshToken>(r => r.UsuarioId == usuario.Id &&
            r.TokenHash != resultado.RefreshToken && r.TokenHash == JwtFunctions.Hash(resultado.RefreshToken))), Times.Once);
        _refresh.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task Refresh_RevocadoOExpirado_SeRechaza()
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Activo = true
        };
        var expirado = new RefreshToken
        {
            Usuario = usuario,
            TokenHash = JwtFunctions.Hash("viejo"),
            ExpiraUtc = _clock.GetUtcNow().AddDays(-1),
            SesionId = Guid.NewGuid()
        };
        _refresh.Setup(x => x.FindByHashAsync(expirado.TokenHash)).ReturnsAsync(expirado);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().RefreshAsync(new RefreshTokenDto { RefreshToken = "viejo" }));
        var revocado = new RefreshToken
        {
            Usuario = usuario,
            TokenHash = JwtFunctions.Hash("usado"),
            ExpiraUtc = _clock.GetUtcNow().AddDays(1),
            RevocadoUtc = _clock.GetUtcNow(),
            SesionId = Guid.NewGuid()
        };
        _refresh.Setup(x => x.FindByHashAsync(revocado.TokenHash)).ReturnsAsync(revocado);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().RefreshAsync(new RefreshTokenDto { RefreshToken = "usado" }));
    }

    [Fact]
    public async Task Refresh_ExpiracionDelTokenConSesionReciente_RechazaSinRotar()
    {
        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            Activo = true
        };
        var now = _clock.GetUtcNow();
        var token = new RefreshToken
        {
            Usuario = user,
            UsuarioId = user.Id,
            SesionId = Guid.NewGuid(),
            TokenHash = JwtFunctions.Hash("expired-only"),
            InicioSesionUtc = now.AddMinutes(-10),
            UltimaActividadUtc = now.AddMinutes(-1),
            ExpiraUtc = now.AddSeconds(-1)
        };
        _refresh.Setup(x => x.FindByHashAsync(token.TokenHash)).ReturnsAsync(token);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().RefreshAsync(new RefreshTokenDto { RefreshToken = "expired-only" }));
        _refresh.Verify(x => x.TryRotateAsync(It.IsAny<Guid>(), It.IsAny<RefreshToken>()), Times.Never);
    }

    [Fact]
    public async Task Refresh_Valido_RotaElAnteriorYRechazaReutilizacion()
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = "u@test.local",
            Activo = true
        };
        var actual = new RefreshToken
        {
            Usuario = usuario,
            UsuarioId = usuario.Id,
            ContextoId = Guid.NewGuid(),
            TokenHash = JwtFunctions.Hash("refresh-inicial"),
            ExpiraUtc = _clock.GetUtcNow().AddHours(8),
            SesionId = Guid.NewGuid(),
            InicioSesionUtc = _clock.GetUtcNow(),
            UltimaActividadUtc = _clock.GetUtcNow()
        };
        _refresh.Setup(x => x.FindByHashAsync(actual.TokenHash)).ReturnsAsync(actual);
        _manager.Setup(x => x.GetRolesAsync(usuario)).ReturnsAsync(new List<string> { "Operador" });
        AllowMembership(usuario);
        _refresh.Setup(x => x.TryRotateAsync(actual.Id, It.IsAny<RefreshToken>()))
            .Callback<Guid, RefreshToken>((_, token) => actual.RevocadoUtc = _clock.GetUtcNow())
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

    [Theory]
    [InlineData("same", true)]
    [InlineData("new-delivery-key", true)]
    [InlineData("new-delivery-key-late", false)]
    [InlineData("different-attempt", false)]
    [InlineData("different-proof", false)]
    [InlineData("different-handle", false)]
    [InlineData("native", false)]
    [InlineData("late", false)]
    [InlineData("revoked-successor", false)]
    [InlineData("expired-successor", false)]
    [InlineData("idle-successor", false)]
    [InlineData("different-context", false)]
    [InlineData("different-session", false)]
    [InlineData("different-organization", false)]
    [InlineData("different-user", false)]
    [InlineData("absolute-successor", false)]
    [InlineData("disabled-user", false)]
    [InlineData("mfa-changed", false)]
    public async Task Refresh_EntregaInterrumpida_SoloRecuperaSucesorExacto(string scenario, bool recover)
    {
        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = "user@example.test",
            Activo = true
        };
        var now = _clock.GetUtcNow();
        var original = new RefreshToken
        {
            Usuario = user,
            UsuarioId = user.Id,
            SesionId = Guid.NewGuid(),
            ContextoId = Guid.NewGuid(),
            InicioSesionUtc = now.AddMinutes(-5),
            UltimaActividadUtc = now.AddMinutes(-1),
            ExpiraUtc = now.AddHours(7),
            TokenHash = JwtFunctions.Hash("initial-test-cookie")
        };
        var proof = new BrowserRefreshAttempt(new string('a', 32), new string('b', 32), new string('C', 64));
        var rows = new Dictionary<string, RefreshToken> { [original.TokenHash] = original };
        _refresh.Setup(x => x.FindByHashAsync(It.IsAny<string>())).ReturnsAsync((string h) => rows.GetValueOrDefault(h));
        _manager.Setup(x => x.GetRolesAsync(user)).ReturnsAsync(new List<string> { "Operador" });
        AllowMembership(user);
        RefreshToken? successor = null;
        _refresh.Setup(x => x.TryRotateAsync(original.Id, It.IsAny<RefreshToken>()))
            .Callback<Guid, RefreshToken>((_, replacement) =>
            {
                original.RevocadoUtc = _clock.GetUtcNow();
                replacement.Usuario = user;
                rows.Add(replacement.TokenHash, replacement);
                successor = replacement;
            }).ReturnsAsync(true);
        var service = SUT();
        var first = await service.RefreshAsync(new RefreshTokenDto
        {
            RefreshToken = "initial-test-cookie",
            BrowserAttempt = proof
        });
        Assert.NotNull(successor);
        Assert.NotNull(original.RevocadoUtc);
        BrowserRefreshAttempt? retryProof = scenario switch
        {
            "different-attempt" => new(proof.Handle, new string('d', 32), proof.Proof),
            "different-proof" => new(proof.Handle, proof.Nonce, new string('D', 64)),
            "different-handle" => new(new string('e', 32), proof.Nonce, proof.Proof),
            "native" => null,
            _ => proof
        };
        if (scenario == "late")
            original.RevocadoUtc = _clock.GetUtcNow().AddSeconds(-16);
        if (scenario == "revoked-successor")
            successor!.RevocadoUtc = _clock.GetUtcNow();
        if (scenario == "expired-successor")
            successor!.ExpiraUtc = _clock.GetUtcNow().AddSeconds(-1);
        if (scenario == "idle-successor")
            successor!.UltimaActividadUtc = _clock.GetUtcNow().AddMinutes(-31);
        if (scenario == "different-context")
            successor!.ContextoId = Guid.NewGuid();
        if (scenario == "different-session")
            successor!.SesionId = Guid.NewGuid();
        if (scenario == "different-organization")
            successor!.OrganizacionId = Guid.NewGuid();
        if (scenario == "different-user")
            successor!.UsuarioId = Guid.NewGuid();
        if (scenario == "absolute-successor")
        {
            original.InicioSesionUtc = now.AddHours(-9);
            successor!.InicioSesionUtc = original.InicioSesionUtc;
        }
        if (scenario == "disabled-user")
            user.Activo = false;
        if (scenario == "mfa-changed")
            user.TwoFactorEnabled = true;
        var request = new RefreshTokenDto
        {
            RefreshToken = "initial-test-cookie",
            BrowserAttempt = retryProof
        };
        if (scenario is "new-delivery-key" or "new-delivery-key-late")
        {
            service = SUT(new JwtOptions
            {
                Issuer = "Orqelith.Tests",
                Audience = "Orqelith.Tests.Api",
                Key = "ClaveLocalSoloParaPruebasDeXunit1234567890ABCDEF",
                RefreshDeliveryKey = "synthetic-new-delivery-key-for-tests-only",
                AcceptLegacyUntilUtc = _clock.GetUtcNow().AddMinutes(10)
            });
            if (scenario == "new-delivery-key-late")
                original.RevocadoUtc = now.AddSeconds(-16);
        }
        if (recover)
        {
            var retry = await service.RefreshAsync(request);
            Assert.Equal(first.RefreshToken, retry.RefreshToken);
            Assert.Equal(first.ContextId, retry.ContextId);
            Assert.Equal(original.UltimaActividadUtc, successor!.UltimaActividadUtc);
            Assert.Equal(original.InicioSesionUtc, successor.InicioSesionUtc);
        }
        else
            await Assert.ThrowsAsync<UnauthorizedAppException>(() => service.RefreshAsync(request));
        Assert.Equal(2, rows.Count);
        _refresh.Verify(x => x.TryRotateAsync(It.IsAny<Guid>(), It.IsAny<RefreshToken>()), Times.Once);
    }

    [Fact]
    public async Task Refresh_RechazaSiNoGanaLaRotacionAtomica()
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Activo = true
        };
        var actual = new RefreshToken
        {
            Usuario = usuario,
            UsuarioId = usuario.Id,
            ContextoId = Guid.NewGuid(),
            TokenHash = JwtFunctions.Hash("simultaneo"),
            ExpiraUtc = _clock.GetUtcNow().AddHours(8),
            SesionId = Guid.NewGuid(),
            InicioSesionUtc = _clock.GetUtcNow(),
            UltimaActividadUtc = _clock.GetUtcNow()
        };
        _refresh.Setup(x => x.FindByHashAsync(actual.TokenHash)).ReturnsAsync(actual);
        _manager.Setup(x => x.GetRolesAsync(usuario)).ReturnsAsync(new List<string> { "Operador" });
        AllowMembership(usuario);
        _refresh.Setup(x => x.TryRotateAsync(actual.Id, It.IsAny<RefreshToken>())).ReturnsAsync(false);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            SUT().RefreshAsync(new RefreshTokenDto { RefreshToken = "simultaneo" }));
        _refresh.Verify(x => x.TryRotateAsync(actual.Id, It.IsAny<RefreshToken>()), Times.Once);
    }

    [Fact]
    public async Task Login_ClaveIncorrecta_IncrementaIntentosDeBloqueo()
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = "usuario@test.local",
            Activo = true
        };
        _usuarios.Setup(x => x.FindByEmailAsync(usuario.Email!)).ReturnsAsync(usuario);
        _manager.SetupGet(x => x.SupportsUserLockout).Returns(true);
        _manager.Setup(x => x.IsLockedOutAsync(usuario)).ReturnsAsync(false);
        _manager.Setup(x => x.CheckPasswordAsync(usuario, "incorrecta")).ReturnsAsync(false);
        _manager.Setup(x => x.AccessFailedAsync(usuario)).ReturnsAsync(IdentityResult.Success);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = usuario.Email!,
            Password = "incorrecta"
        }));
        _manager.Verify(x => x.AccessFailedAsync(usuario), Times.Once);
    }

    [Fact]
    public async Task Login_CuentaBloqueada_NoVerificaContrasenaNiEmiteTokens()
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = "bloqueado@test.local",
            Activo = true
        };
        _usuarios.Setup(x => x.FindByEmailAsync(usuario.Email!)).ReturnsAsync(usuario);
        _manager.SetupGet(x => x.SupportsUserLockout).Returns(true);
        _manager.Setup(x => x.IsLockedOutAsync(usuario)).ReturnsAsync(true);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = usuario.Email!,
            Password = "Clave#2026"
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
        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            Activo = true
        };
        var token = new RefreshToken
        {
            UsuarioId = user.Id,
            Usuario = user,
            SesionId = Guid.NewGuid(),
            TokenHash = JwtFunctions.Hash("sin-actividad"),
            InicioSesionUtc = _clock.GetUtcNow().AddHours(-1),
            UltimaActividadUtc = _clock.GetUtcNow().AddMinutes(-31),
            ExpiraUtc = _clock.GetUtcNow().AddHours(7)
        };
        _refresh.Setup(x => x.FindByHashAsync(token.TokenHash)).ReturnsAsync(token);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().RefreshAsync(new RefreshTokenDto
        {
            RefreshToken = "sin-actividad"
        }));
        _refresh.Verify(x => x.TryRotateAsync(It.IsAny<Guid>(), It.IsAny<RefreshToken>()), Times.Never);
    }

    [Fact]
    public async Task Refresh_SesionAbsolutaDe8Horas_RechazaSinRotar()
    {
        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            Activo = true
        };
        var token = new RefreshToken
        {
            UsuarioId = user.Id,
            Usuario = user,
            SesionId = Guid.NewGuid(),
            TokenHash = JwtFunctions.Hash("mas-de-ocho-horas"),
            InicioSesionUtc = _clock.GetUtcNow().AddHours(-8).AddMinutes(-1),
            UltimaActividadUtc = _clock.GetUtcNow().AddMinutes(-2),
            ExpiraUtc = _clock.GetUtcNow().AddHours(1)
        };
        _refresh.Setup(x => x.FindByHashAsync(token.TokenHash)).ReturnsAsync(token);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().RefreshAsync(new RefreshTokenDto
        {
            RefreshToken = "mas-de-ocho-horas"
        }));
        _refresh.Verify(x => x.TryRotateAsync(It.IsAny<Guid>(), It.IsAny<RefreshToken>()), Times.Never);
    }

    [Theory]
    [InlineData("recovery")]
    [InlineData("totp")]
    [InlineData("invalid")]
    [InlineData("replay")]
    [InlineData("disabled")]
    [InlineData("audit-failure")]
    public async Task Login_RecoveryCodeAudit_RecordsOnlyConsumedCredentials(string scenario)
    {
        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = "audit@example.test",
            Activo = scenario != "disabled",
            TwoFactorEnabled = true
        };
        _usuarios.Setup(x => x.FindByEmailAsync(user.Email!)).ReturnsAsync(user);
        _manager.Setup(x => x.CheckPasswordAsync(user, "test-password")).ReturnsAsync(true);
        _manager.Setup(x => x.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);
        _manager.Setup(x => x.GetRolesAsync(user)).ReturnsAsync(new List<string> { "Operador" });
        AllowMembership(user);
        var codes = await MfaCredentialService.GenerateRecoveryCodesAsync(_manager.Object, user);
        var trace = "recovery-audit-test";
        _security.Setup(x => x.RecordRecoveryCodeUseAsync(user.Id, trace)).Returns(Task.CompletedTask);
        var dto = new LoginDto { Email = user.Email!, Password = "test-password", CodigoMfa = codes[0] };
        var transaction = new Mock<IDbContextTransaction>();
        transaction.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        transaction.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);
        _security.Setup(x => x.BeginAsync()).ReturnsAsync(transaction.Object);
        if (scenario == "totp")
        {
            dto.CodigoMfa = "123456";
            _manager.Setup(x => x.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, dto.CodigoMfa)).ReturnsAsync(true);
            _manager.Setup(x => x.GetAuthenticatorKeyAsync(user)).ReturnsAsync("SYNTHETICKEY");
        }
        if (scenario == "invalid")
            dto.CodigoMfa = "not-a-valid-code";
        if (scenario == "audit-failure")
            _security.Setup(x => x.RecordRecoveryCodeUseAsync(user.Id, trace)).ThrowsAsync(new InvalidOperationException("Synthetic audit failure"));

        var service = SUT();
        if (scenario == "audit-failure")
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.LoginAsync(dto, trace));
            transaction.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        }
        else if (scenario is "disabled" or "invalid")
        {
            await Assert.ThrowsAsync<UnauthorizedAppException>(() => service.LoginAsync(dto, trace));
            transaction.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
        else
        {
            Assert.False(string.IsNullOrEmpty((await service.LoginAsync(dto, trace)).AccessToken));
            if (scenario == "replay")
                await Assert.ThrowsAsync<UnauthorizedAppException>(() => service.LoginAsync(dto, trace));
        }
        _security.Verify(x => x.RecordRecoveryCodeUseAsync(It.IsAny<Guid>(), It.IsAny<string>()),
            scenario is "totp" or "invalid" ? Times.Never() : Times.Once());
        _refresh.Verify(x => x.AddAsync(It.IsAny<RefreshToken>()),
            scenario is "recovery" or "replay" or "totp" ? Times.Once() : Times.Never());
    }

    [Fact]
    public async Task Login_MfaActivado_SinCodigoNoEmiteSesion()
    {
        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = "mfa@test.local",
            Activo = true,
            TwoFactorEnabled = true
        };
        _usuarios.Setup(x => x.FindByEmailAsync(user.Email!)).ReturnsAsync(user);
        _manager.Setup(x => x.CheckPasswordAsync(user, "Clave#2026")).ReturnsAsync(true);
        _manager.SetupGet(x => x.SupportsUserLockout).Returns(true);
        _manager.Setup(x => x.IsLockedOutAsync(user)).ReturnsAsync(false);
        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = user.Email!,
            Password = "Clave#2026",
            CodigoMfa = null
        }));
        Assert.Equal("Código MFA requerido.", error.Message);
        _manager.Verify(x => x.AccessFailedAsync(user), Times.Never);
        _manager.Verify(x => x.ResetAccessFailedCountAsync(user), Times.Never);
        _refresh.Verify(x => x.AddAsync(It.IsAny<RefreshToken>()), Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Login_CincoFallos_BloqueaYNoEmiteSesion(bool mfa)
    {
        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = "lockout@test.local",
            Activo = true,
            TwoFactorEnabled = mfa
        };
        var failures = 0;
        _usuarios.Setup(x => x.FindByEmailAsync(user.Email!)).ReturnsAsync(user);
        _manager.SetupGet(x => x.SupportsUserLockout).Returns(true);
        _manager.Setup(x => x.IsLockedOutAsync(user)).ReturnsAsync(() => failures >= 5);
        _manager.Setup(x => x.CheckPasswordAsync(user, "clave")).ReturnsAsync(mfa);
        _manager.Setup(x => x.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, "000000")).ReturnsAsync(false);
        _manager.Setup(x => x.AccessFailedAsync(user)).Callback(() => failures++).ReturnsAsync(IdentityResult.Success);
        var dto = new LoginDto
        {
            Email = user.Email!,
            Password = "clave",
            CodigoMfa = "000000"
        };
        for (var i = 1; i <= 5; i++)
        {
            var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(dto));
            Assert.Equal(i, failures);
            Assert.Equal("Credenciales inválidas.", error.Message);
        }
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => SUT().LoginAsync(dto));
        _manager.Verify(x => x.AccessFailedAsync(user), Times.Exactly(5));
        _manager.Verify(x => x.ResetAccessFailedCountAsync(user), Times.Never);
        _refresh.Verify(x => x.AddAsync(It.IsAny<RefreshToken>()), Times.Never);
    }

    [Fact]
    public async Task Login_MfaIncorrecto_ErrorAlGuardar_NoEmiteSesion()
    {
        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = "mfa@test.local",
            Activo = true,
            TwoFactorEnabled = true
        };
        _usuarios.Setup(x => x.FindByEmailAsync(user.Email!)).ReturnsAsync(user);
        _manager.SetupGet(x => x.SupportsUserLockout).Returns(true);
        _manager.Setup(x => x.IsLockedOutAsync(user)).ReturnsAsync(false);
        _manager.Setup(x => x.CheckPasswordAsync(user, "clave")).ReturnsAsync(true);
        _manager.Setup(x => x.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, "000000")).ReturnsAsync(false);
        _manager.Setup(x => x.AccessFailedAsync(user)).ReturnsAsync(IdentityResult.Failed(new IdentityError { Code = "ConcurrencyFailure" }));
        await Assert.ThrowsAsync<BusinessException>(() => SUT().LoginAsync(new LoginDto
        {
            Email = user.Email!,
            Password = "clave",
            CodigoMfa = "000000"
        }));
        _refresh.Verify(x => x.AddAsync(It.IsAny<RefreshToken>()), Times.Never);
    }
}
