using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;

namespace Pedidos.Infrastructure.Resilience;


public static class ResiliencePipelines
{
    public const string Database = "database";

    public static IServiceCollection AddDatabaseResilience(this IServiceCollection services)
    {
        services.AddResiliencePipeline(Database, (builder, context) =>
        {
            var options = context.ServiceProvider.GetRequiredService<IOptions<ResilienceOptions>>().Value;
            var logger = context.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Resilience.Database");
            var shouldHandle = new PredicateBuilder().Handle<Exception>(SqlTransientErrorDetector.IsTransient);

            builder
                .AddRetry(new RetryStrategyOptions
                {
                    ShouldHandle = shouldHandle,
                    MaxRetryAttempts = options.MaxRetryAttempts,
                    Delay = TimeSpan.FromMilliseconds(options.BaseDelayMilliseconds),
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    OnRetry = args =>
                    {
                        logger.LogWarning(args.Outcome.Exception,
                            "Reintento {Attempt} de operación de base de datos en {Delay} ms",
                            args.AttemptNumber + 1, args.RetryDelay.TotalMilliseconds);
                        return ValueTask.CompletedTask;
                    }
                })
                .AddCircuitBreaker(new CircuitBreakerStrategyOptions
                {
                    ShouldHandle = shouldHandle,
                    FailureRatio = options.CircuitBreakerFailureRatio,
                    MinimumThroughput = options.CircuitBreakerMinimumThroughput,
                    SamplingDuration = TimeSpan.FromSeconds(options.CircuitBreakerSamplingSeconds),
                    BreakDuration = TimeSpan.FromSeconds(options.CircuitBreakerBreakSeconds),
                    OnOpened = args =>
                    {
                        logger.LogError(args.Outcome.Exception,
                            "Circuit breaker ABIERTO por {BreakDuration}s: la base de datos no responde", args.BreakDuration.TotalSeconds);
                        return ValueTask.CompletedTask;
                    },
                    OnHalfOpened = _ =>
                    {
                        logger.LogInformation("Circuit breaker SEMI-ABIERTO: probando la base de datos");
                        return ValueTask.CompletedTask;
                    },
                    OnClosed = _ =>
                    {
                        logger.LogInformation("Circuit breaker CERRADO: base de datos operativa");
                        return ValueTask.CompletedTask;
                    }
                })
                .AddTimeout(TimeSpan.FromSeconds(options.TimeoutSeconds));
        });

        return services;
    }
}
