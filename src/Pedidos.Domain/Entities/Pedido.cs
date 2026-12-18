using Pedidos.Domain.Common;
using Pedidos.Domain.Enums;
using Pedidos.Domain.Exceptions;

namespace Pedidos.Domain.Entities;


public sealed class Pedido : AuditableEntity, ISoftDeletable
{
    public const int NumeroPedidoMaxLength = 50;
    public const int ClienteMaxLength = 150;
    public const decimal TotalMaximo = 99_999_999.99m; // DECIMAL(10,2)

    public string NumeroPedido { get; private set; } = string.Empty;
    public string Cliente { get; private set; } = string.Empty;
    public DateTime Fecha { get; private set; }
    public decimal Total { get; private set; }
    public EstadoPedido Estado { get; private set; }

    public bool Eliminado { get; private set; }
    public DateTime? FechaEliminacion { get; private set; }
    public string? EliminadoPor { get; private set; }

    // Requerido por EF Core.
    private Pedido() { }

    public static Pedido Crear(string numeroPedido, string cliente, DateTime fecha, decimal total, EstadoPedido estado)
    {
        var pedido = new Pedido();
        pedido.EstablecerDatos(numeroPedido, cliente, fecha, total, estado);
        return pedido;
    }

    public void Actualizar(string numeroPedido, string cliente, DateTime fecha, decimal total, EstadoPedido estado)
    {
        if (Eliminado)
            throw new DomainException("No se puede modificar un pedido eliminado.");

        EstablecerDatos(numeroPedido, cliente, fecha, total, estado);
    }

    public void Eliminar(string? usuario, DateTime fechaUtc)
    {
        if (Eliminado)
            throw new DomainException("El pedido ya se encuentra eliminado.");

        Eliminado = true;
        FechaEliminacion = fechaUtc;
        EliminadoPor = usuario;
    }

    public void Restaurar()
    {
        if (!Eliminado)
            throw new DomainException("El pedido no se encuentra eliminado.");

        Eliminado = false;
        FechaEliminacion = null;
        EliminadoPor = null;
    }

    private void EstablecerDatos(string numeroPedido, string cliente, DateTime fecha, decimal total, EstadoPedido estado)
    {
        if (string.IsNullOrWhiteSpace(numeroPedido))
            throw new DomainException("El número de pedido es obligatorio.");
        if (numeroPedido.Trim().Length > NumeroPedidoMaxLength)
            throw new DomainException($"El número de pedido no puede superar {NumeroPedidoMaxLength} caracteres.");
        if (string.IsNullOrWhiteSpace(cliente))
            throw new DomainException("El cliente es obligatorio.");
        if (cliente.Trim().Length > ClienteMaxLength)
            throw new DomainException($"El cliente no puede superar {ClienteMaxLength} caracteres.");
        if (total <= 0)
            throw new DomainException("El total del pedido debe ser mayor a 0.");
        if (total > TotalMaximo)
            throw new DomainException($"El total del pedido no puede superar {TotalMaximo:N2}.");
        if (!Enum.IsDefined(estado))
            throw new DomainException("El estado del pedido no es válido.");

        NumeroPedido = numeroPedido.Trim().ToUpperInvariant();
        Cliente = cliente.Trim();
        Fecha = fecha;
        Total = decimal.Round(total, 2, MidpointRounding.AwayFromZero);
        Estado = estado;
    }
}
