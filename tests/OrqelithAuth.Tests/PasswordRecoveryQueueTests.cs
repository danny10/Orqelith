using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OrqelithAuth.Modules.Auth.Controllers;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.EmailSecurity.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class PasswordRecoveryQueueTests
{
    private static Mock<UserManager<Usuario>> Users()
    {
        var logger = NullLogger<UserManager<Usuario>>.Instance;
        var users = new Mock<UserManager<Usuario>>(MockBehavior.Strict,
            Mock.Of<IUserStore<Usuario>>(), null!, null!, null!, null!, null!, null!, null!, logger);
        // Identity assigns the virtual Logger property in its constructor, before any business call.
        // Permit only this property while keeping every Identity operation strict.
        users.SetupProperty(x => x.Logger, logger);
        return users;
    }
    private static IConfiguration Config(bool enabled = true) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["Mail:SecurityFlowsEnabled"] = enabled.ToString() }).Build();
    private static EmailSecurityService Service(Mock<UserManager<Usuario>> users, Mock<ISecurityEmailDelivery> mail,
        IPasswordRecoveryQueue queue, bool enabled = true) => new(users.Object, null!, mail.Object, Config(enabled), queue);

    [Fact]
    public async Task RequestsReturnAfterPersistenceWithoutIdentityOrSmtp()
    {
        var users = Users();
        var mail = new Mock<ISecurityEmailDelivery>(MockBehavior.Strict);
        var queue = new Mock<IPasswordRecoveryQueue>(MockBehavior.Strict);
        foreach (var email in new[] { "known@example.test", "unknown@example.test" })
            queue.Setup(x => x.EnqueueAsync(email)).Returns(Task.CompletedTask);
        var service = Service(users, mail, queue.Object);
        await service.RequestResetAsync(new ResetRequestDto("known@example.test"));
        await service.RequestResetAsync(new ResetRequestDto("unknown@example.test"));
        queue.Verify(x => x.EnqueueAsync("known@example.test"), Times.Once);
        queue.Verify(x => x.EnqueueAsync("unknown@example.test"), Times.Once);
        users.Verify(x => x.FindByEmailAsync(It.IsAny<string>()), Times.Never);
        mail.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task OverloadRejectsEveryAddressWithoutLookingItUp()
    {
        var users = Users();
        var mail = new Mock<ISecurityEmailDelivery>(MockBehavior.Strict);
        var queue = new Mock<IPasswordRecoveryQueue>();
        queue.Setup(x => x.EnqueueAsync(It.IsAny<string>())).ThrowsAsync(new RecoveryQueueUnavailableException());
        var service = Service(users, mail, queue.Object);
        foreach (var email in new[] { "known@example.test", "unknown@example.test" })
            Assert.Equal(503, (await Assert.ThrowsAsync<RecoveryQueueUnavailableException>(() => service.RequestResetAsync(new ResetRequestDto(email)))).StatusCode);
        users.Verify(x => x.FindByEmailAsync(It.IsAny<string>()), Times.Never);
        mail.VerifyNoOtherCalls();
    }

    private static PasswordRecoveryLease Lease() => new(Guid.NewGuid(), Guid.NewGuid(), "synthetic-protected", 1, DateTimeOffset.UtcNow.AddMinutes(20));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WorkerAcknowledgesUnknownAndEligibleAccountOrRetriesFailure(bool failFirstDelivery)
    {
        var users = Users();
        var mail = new Mock<ISecurityEmailDelivery>(MockBehavior.Strict);
        var queue = new Mock<IPasswordRecoveryQueue>(MockBehavior.Strict);
        var unknown = Lease();
        var first = Lease();
        var second = Lease();
        queue.SetupSequence(x => x.ClaimAsync(It.IsAny<CancellationToken>())).ReturnsAsync(unknown).ReturnsAsync(first).ReturnsAsync(second).ReturnsAsync((PasswordRecoveryLease?)null);
        queue.Setup(x => x.Unprotect(unknown)).Returns("unknown@example.test");
        queue.Setup(x => x.CompleteAsync(unknown, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        users.Setup(x => x.FindByEmailAsync("unknown@example.test")).ReturnsAsync((Usuario?)null);
        var firstUser = new Usuario { Id = Guid.NewGuid(), Email = "first@example.test", EmailConfirmed = true, Activo = true };
        var secondUser = new Usuario { Id = Guid.NewGuid(), Email = "second@example.test", EmailConfirmed = true, Activo = true };
        foreach (var (lease, user) in new[] { (first, firstUser), (second, secondUser) })
        {
            queue.Setup(x => x.Unprotect(lease)).Returns(user.Email!);
            users.Setup(x => x.FindByEmailAsync(user.Email!)).ReturnsAsync(user);
            users.Setup(x => x.GeneratePasswordResetTokenAsync(user)).ReturnsAsync("synthetic-reset-token");
        }
        if (failFirstDelivery)
        {
            mail.Setup(x => x.SendAsync(firstUser.Email!, It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(new DependencyException("synthetic failure"));
            queue.Setup(x => x.RetryAsync(first, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        }
        else
        {
            mail.Setup(x => x.SendAsync(firstUser.Email!, It.IsAny<string>(), It.IsAny<string>())).Returns(Task.CompletedTask);
            queue.Setup(x => x.CompleteAsync(first, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        }
        mail.Setup(x => x.SendAsync(secondUser.Email!, It.IsAny<string>(), It.Is<string>(body => body.Contains("synthetic-reset-token")))).Returns(Task.CompletedTask);
        queue.Setup(x => x.CompleteAsync(second, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var services = new ServiceCollection();
        services.AddSingleton(queue.Object);
        services.AddScoped(_ => Service(users, mail, queue.Object));
        await using var provider = services.BuildServiceProvider();
        using var worker = new PasswordRecoveryWorker(provider.GetRequiredService<IServiceScopeFactory>(), Config(), NullLogger<PasswordRecoveryWorker>.Instance, TimeProvider.System);
        for (var i = 0; i < 3; i++)
            Assert.True(await worker.ProcessOneAsync(default));
        Assert.False(await worker.ProcessOneAsync(default));
        queue.Verify(x => x.CompleteAsync(unknown, It.IsAny<CancellationToken>()), Times.Once);
        queue.Verify(x => x.CompleteAsync(second, It.IsAny<CancellationToken>()), Times.Once);
        queue.Verify(x => x.CompleteAsync(first, It.IsAny<CancellationToken>()), failFirstDelivery ? Times.Never() : Times.Once());
        queue.Verify(x => x.RetryAsync(first, It.IsAny<CancellationToken>()), failFirstDelivery ? Times.Once() : Times.Never());
        queue.Verify(x => x.RetryAsync(unknown, It.IsAny<CancellationToken>()), Times.Never);
        queue.Verify(x => x.RetryAsync(second, It.IsAny<CancellationToken>()), Times.Never);
        users.Verify(x => x.FindByEmailAsync("unknown@example.test"), Times.Once);
        users.Verify(x => x.GeneratePasswordResetTokenAsync(firstUser), Times.Once);
        users.Verify(x => x.GeneratePasswordResetTokenAsync(secondUser), Times.Once);
        mail.Verify(x => x.SendAsync(firstUser.Email!, It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        mail.Verify(x => x.SendAsync(secondUser.Email!, It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        mail.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DisabledFlowRejectsBeforeIdentityOrQueue()
    {
        var users = Users();
        var mail = new Mock<ISecurityEmailDelivery>(MockBehavior.Strict);
        var queue = new Mock<IPasswordRecoveryQueue>(MockBehavior.Strict);
        await Assert.ThrowsAsync<ForbiddenAppException>(() => Service(users, mail, queue.Object, false).RequestResetAsync(new ResetRequestDto("synthetic@example.test")));
        users.Verify(x => x.FindByEmailAsync(It.IsAny<string>()), Times.Never);
        queue.VerifyNoOtherCalls();
    }
}
