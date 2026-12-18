using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using Pedidos.Infrastructure.Resilience;

namespace Pedidos.Infrastructure.Persistence;


public static class DatabaseInitializer
{
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PedidosDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));


        var startupRetry = new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                ShouldHandle = new PredicateBuilder().Handle<Exception>(SqlTransientErrorDetector.IsTransient),
                MaxRetryAttempts = 5,
                Delay = TimeSpan.FromSeconds(2),
                BackoffType = DelayBackoffType.Exponential,
                OnRetry = a =>
                {
                    logger.LogWarning("Base de datos no disponible, reintento {Attempt} de migración", a.AttemptNumber + 1);
                    return ValueTask.CompletedTask;
                }
            })
            .Build();

        await startupRetry.ExecuteAsync(async token =>
        {
            var pendientes = (await db.Database.GetPendingMigrationsAsync(token)).ToList();
            if (pendientes.Count == 0)
            {
                logger.LogInformation("Base de datos al día. No hay migraciones pendientes.");
                return;
            }

            logger.LogInformation("Aplicando {Count} migraciones: {Migrations}", pendientes.Count, pendientes);
            await db.Database.MigrateAsync(token);
            logger.LogInformation("Migraciones aplicadas correctamente.");
        }, ct);
    }
}
