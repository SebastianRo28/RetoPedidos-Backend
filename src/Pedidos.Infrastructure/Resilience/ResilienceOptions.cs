using System.ComponentModel.DataAnnotations;

namespace Pedidos.Infrastructure.Resilience;


public sealed class ResilienceOptions
{
    public const string SectionName = "Resilience";

    [Range(0, 10)] public int MaxRetryAttempts { get; init; } = 3;
    [Range(10, 10_000)] public int BaseDelayMilliseconds { get; init; } = 200;
    [Range(0.01, 1.0)] public double CircuitBreakerFailureRatio { get; init; } = 0.5;
    [Range(2, 1000)] public int CircuitBreakerMinimumThroughput { get; init; } = 5;
    [Range(1, 600)] public int CircuitBreakerSamplingSeconds { get; init; } = 30;
    [Range(1, 600)] public int CircuitBreakerBreakSeconds { get; init; } = 15;
    [Range(1, 120)] public int TimeoutSeconds { get; init; } = 10;
}
