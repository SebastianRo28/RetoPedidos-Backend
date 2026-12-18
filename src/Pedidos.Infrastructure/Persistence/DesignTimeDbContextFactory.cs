using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Pedidos.Infrastructure.Persistence;


internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PedidosDbContext>
{
    public PedidosDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("PEDIDOS_DESIGN_CONNECTION")
            ?? "Server=.\\SQLEXPRESS;Database=PedidosDB;Trusted_Connection=True;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<PedidosDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new PedidosDbContext(options);
    }
}
