namespace Pedidos.Api.Options;

public sealed class RateLimitingSettings
{
    public const string SectionName = "RateLimiting";
    public const string LoginPolicy = "login";
    public const string ApiPolicy = "api";

    public LimitSettings Login { get; init; } = new() { PermitLimit = 10, WindowSeconds = 60 };
    public LimitSettings Api { get; init; } = new() { PermitLimit = 100, WindowSeconds = 60 };

    public sealed class LimitSettings
    {
        public int PermitLimit { get; init; }
        public int WindowSeconds { get; init; }
    }
}
