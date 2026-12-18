using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Pedidos.Api.Middleware;
using Pedidos.Api.Options;
using Pedidos.Api.Services;
using Pedidos.Application.Abstractions.Security;
using Pedidos.Infrastructure.Persistence;
using Pedidos.Infrastructure.Security;

namespace Pedidos.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public const string AdminPolicy = "AdminOnly";
    public const string CorsPolicy = "Frontend";

    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
            ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier);
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddJwtAuthentication(configuration);
        services.AddRateLimitingPolicies(configuration);
        services.AddSwaggerWithJwt();

        services.AddCors(o => o.AddPolicy(CorsPolicy, p => p
            .WithOrigins(configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:5173"])
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders("Retry-After")));

        services.AddHealthChecks().AddDbContextCheck<PedidosDbContext>("database");

        return services;
    }

    private static void AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
                  ?? throw new InvalidOperationException("Falta la sección de configuración 'Jwt'.");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.MapInboundClaims = false;
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    RoleClaimType = "role",
                    NameClaimType = "name"
                };

                o.Events = new JwtBearerEvents
                {
                    // Respuestas 401/403 consistentes en formato ProblemDetails.
                    OnChallenge = async ctx =>
                    {
                        ctx.HandleResponse();
                        var expirado = ctx.AuthenticateFailure is SecurityTokenExpiredException;
                        if (expirado) ctx.Response.Headers.Append("X-Token-Expired", "true");

                        await WriteProblemAsync(ctx.HttpContext, StatusCodes.Status401Unauthorized, "No autenticado",
                            expirado ? "El token ha expirado. Inicie sesión nuevamente."
                                     : "Se requiere un token Bearer válido para acceder a este recurso.");
                    },
                    OnForbidden = ctx => WriteProblemAsync(ctx.HttpContext, StatusCodes.Status403Forbidden, "Acceso denegado",
                        "No tiene permisos suficientes para realizar esta acción.")
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AdminPolicy, p => p.RequireAuthenticatedUser().RequireRole("Admin"));
    }

    private static void AddRateLimitingPolicies(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(RateLimitingSettings.SectionName).Get<RateLimitingSettings>() ?? new RateLimitingSettings();

        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = async (ctx, ct) =>
            {
                if (ctx.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    ctx.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();

                await WriteProblemAsync(ctx.HttpContext, StatusCodes.Status429TooManyRequests, "Demasiadas solicitudes",
                    "Ha superado el límite de solicitudes permitido. Intente nuevamente más tarde.");
            };


            o.AddPolicy(RateLimitingSettings.LoginPolicy, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "anon",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = settings.Login.PermitLimit,
                    Window = TimeSpan.FromSeconds(settings.Login.WindowSeconds),
                    QueueLimit = 0
                }));


            o.AddPolicy(RateLimitingSettings.ApiPolicy, http => RateLimitPartition.GetSlidingWindowLimiter(
                http.User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? http.Connection.RemoteIpAddress?.ToString() ?? "anon",
                _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = settings.Api.PermitLimit,
                    Window = TimeSpan.FromSeconds(settings.Api.WindowSeconds),
                    SegmentsPerWindow = 6,
                    QueueLimit = 0
                }));
        });
    }

    private static void AddSwaggerWithJwt(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(o =>
        {
            o.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Pedidos API",
                Version = "v1",
                Description = "API REST para la gestión de pedidos con autenticación JWT (Reto Técnico Fullstack Senior)."
            });

            var scheme = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Ingrese el token JWT obtenido en /auth/login",
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            };
            o.AddSecurityDefinition("Bearer", scheme);
            o.AddSecurityRequirement(new OpenApiSecurityRequirement { [scheme] = [] });

            var xml = Path.Combine(AppContext.BaseDirectory, $"{typeof(ServiceCollectionExtensions).Assembly.GetName().Name}.xml");
            if (File.Exists(xml)) o.IncludeXmlComments(xml);
        });
    }

    private static async Task WriteProblemAsync(HttpContext http, int status, string title, string detail)
    {
        http.Response.StatusCode = status;
        var service = http.RequestServices.GetRequiredService<IProblemDetailsService>();
        await service.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Type = $"https://httpstatuses.io/{status}",
                Instance = http.Request.Path
            }
        });
    }
}
