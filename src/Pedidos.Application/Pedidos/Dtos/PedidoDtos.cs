namespace Pedidos.Application.Pedidos.Dtos;

public sealed record PedidoDto(
    int Id,
    string NumeroPedido,
    string Cliente,
    DateOnly Fecha,
    decimal Total,
    string Estado,
    DateTime FechaCreacion,
    string? CreadoPor,
    DateTime? FechaModificacion,
    string? ModificadoPor);

public sealed record PedidoEliminadoDto(
    int Id,
    string NumeroPedido,
    string Cliente,
    DateOnly Fecha,
    decimal Total,
    string Estado,
    DateTime? FechaEliminacion,
    string? EliminadoPor);


public interface IPedidoCommand
{
    string NumeroPedido { get; }
    string Cliente { get; }
    DateOnly Fecha { get; }
    decimal Total { get; }
    string Estado { get; }
}

public sealed record CrearPedidoRequest(string NumeroPedido, string Cliente, DateOnly Fecha, decimal Total, string Estado) : IPedidoCommand;

public sealed record ActualizarPedidoRequest(string NumeroPedido, string Cliente, DateOnly Fecha, decimal Total, string Estado) : IPedidoCommand;


public sealed class PedidoQueryParams
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string? Search { get; init; }
    public string? Estado { get; init; }
    public DateOnly? FechaDesde { get; init; }
    public DateOnly? FechaHasta { get; init; }
    public string? SortBy { get; init; } = "fecha";
    public string? SortDir { get; init; } = "desc";
}


public sealed record PedidoFiltro(
    int Page,
    int PageSize,
    string? Search,
    Domain.Enums.EstadoPedido? Estado,
    DateTime? FechaDesde,
    DateTime? FechaHasta,
    string SortBy,
    bool Descending);

public sealed record EstadoResumenDto(string Estado, int Cantidad, decimal Monto);

public sealed record ResumenPedidosDto(int TotalPedidos, decimal MontoTotal, decimal TicketPromedio, IReadOnlyList<EstadoResumenDto> PorEstado);

public sealed record SiguienteNumeroDto(string NumeroPedido);
