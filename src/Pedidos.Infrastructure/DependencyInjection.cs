using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pedidos.Application.Abstractions.Persistence;
using Pedidos.Application.Abstractions.Security;
using Pedidos.Infrastructure.Persistence;
using Pedidos.Infrastructure.Persistence.Interceptors;
using Pedidos.Infrastructure.Persistence.Repositories;
using Pedidos.Infrastructure.Resilience;
using Pedidos.Infrastructure.Security;

namespace Pedidos.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("PedidosDb")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'ConnectionStrings:PedidosDb'.");

        services.AddOptions<JwtOptions>().Bind(configuration.GetSection(JwtOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<ResilienceOptions>().Bind(configuration.GetSection(ResilienceOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();

        services.AddScoped<AuditableEntityInterceptor>();
        services.AddDbContext<PedidosDbContext>((sp, options) =>
        {
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(PedidosDbContext).Assembly.FullName);
                sql.CommandTimeout(30);
            });
            options.AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>());
        });

        services.AddDatabaseResilience();

        services.AddScoped<IPedidoRepository, PedidoRepository>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

        return services;
    }
}
