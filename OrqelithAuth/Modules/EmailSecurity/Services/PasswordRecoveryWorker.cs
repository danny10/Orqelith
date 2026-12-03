using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace OrqelithAuth.Modules.EmailSecurity.Services;

public sealed class PasswordRecoveryWorker(IServiceScopeFactory scopes, IConfiguration configuration,
    ILogger<PasswordRecoveryWorker> logger, TimeProvider clock) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (configuration.GetValue("Mail:SecurityFlowsEnabled", false))
                {
                    if (await ProcessOneAsync(stoppingToken))
                        continue;
                }
                else
                {
                    // Retention still applies when delivery is disabled.
                    await using var scope = scopes.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<IPasswordRecoveryQueue>().PurgeAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception)
            {
                // SQL outage or interrupted acknowledgement: lease recovery will retry on restart.
                logger.LogWarning("Cola de recuperación temporalmente no disponible. Tipo {ExceptionType}", exception.GetType().Name);
            }
            try
            {
                var interval = configuration.GetValue("Mail:SecurityFlowsEnabled", false) ? 2 : 60;
                await Task.Delay(TimeSpan.FromSeconds(interval), clock, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }

    public async Task<bool> ProcessOneAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var queue = scope.ServiceProvider.GetRequiredService<IPasswordRecoveryQueue>();
        var lease = await queue.ClaimAsync(cancellationToken);
        if (lease is null)
            return false;
        try
        {
            // No email or token is put in logs or in persistent queue plaintext.
            if (clock.GetUtcNow() < lease.ExpiresUtc)
                await scope.ServiceProvider.GetRequiredService<EmailSecurityService>().DeliverResetAsync(queue.Unprotect(lease));
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("No fue posible procesar una solicitud de recuperación. Tipo {ExceptionType}", exception.GetType().Name);
            if (!await queue.RetryAsync(lease, cancellationToken))
                logger.LogWarning("La solicitud de recuperación perdió su reserva de procesamiento.");
            return true;
        }
        // SMTP cannot be enlisted in a SQL transaction. A crash before acknowledgement can deliver twice.
        if (!await queue.CompleteAsync(lease, cancellationToken))
            logger.LogWarning("La solicitud de recuperación perdió su reserva de procesamiento.");
        return true;
    }
}
