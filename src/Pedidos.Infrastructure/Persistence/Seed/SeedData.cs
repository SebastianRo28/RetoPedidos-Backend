using Pedidos.Domain.Enums;

namespace Pedidos.Infrastructure.Persistence.Seed;


internal static class SeedData
{
    private static readonly DateTime FechaSeed = new(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static readonly object[] Usuarios =
    [
        new
        {
            Id = 1, Email = "admin@pedidos.com", NombreCompleto = "Administrador del Sistema",
            PasswordHash = "$2a$11$so8C5AtLTxSPYO0A42N2muoxJQsB07eoe5DbVHt3Egoqs3clcDCpu",
            Rol = RolUsuario.Admin, Activo = true, FechaCreacion = FechaSeed
        },
        new
        {
            Id = 2, Email = "user@email.com", NombreCompleto = "Usuario Operador",
            PasswordHash = "$2a$11$WTe0Y5uJdYee4k1s04H0B.NbIdysrkac5pP9jyeVUtUkBmt3pUUzW",
            Rol = RolUsuario.User, Activo = true, FechaCreacion = FechaSeed
        }
    ];

    public static readonly object[] Pedidos =
    [
        Pedido(1, "PED-001", "Juan Perez", new DateTime(2025, 1, 10), 250.75m, EstadoPedido.Registrado),
        Pedido(2, "PED-002", "María Gómez", new DateTime(2025, 1, 12), 1320.00m, EstadoPedido.EnProceso),
        Pedido(3, "PED-003", "Comercial Andina S.A.C.", new DateTime(2025, 1, 15), 5480.90m, EstadoPedido.Enviado),
        Pedido(4, "PED-004", "Carlos Ramírez", new DateTime(2025, 1, 18), 89.99m, EstadoPedido.Entregado),
        Pedido(5, "PED-005", "Lucía Fernández", new DateTime(2025, 1, 20), 640.50m, EstadoPedido.Cancelado),
        Pedido(6, "PED-006", "Distribuidora del Sur", new DateTime(2025, 2, 2), 12750.00m, EstadoPedido.Registrado),
        Pedido(7, "PED-007", "Ana Torres", new DateTime(2025, 2, 5), 310.25m, EstadoPedido.EnProceso),
        Pedido(8, "PED-008", "Pedro Castillo", new DateTime(2025, 2, 9), 1999.99m, EstadoPedido.Entregado)
    ];

    private static object Pedido(int id, string numero, string cliente, DateTime fecha, decimal total, EstadoPedido estado) => new
    {
        Id = id, NumeroPedido = numero, Cliente = cliente, Fecha = fecha, Total = total, Estado = estado,
        Eliminado = false, FechaCreacion = FechaSeed, CreadoPor = "seed"
    };
}
