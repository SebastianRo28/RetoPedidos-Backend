using Pedidos.Domain.Entities;

namespace Pedidos.Application.Pedidos.Dtos;

internal static class PedidoMappings
{
    public static PedidoDto ToDto(this Pedido p) => new(
        p.Id, p.NumeroPedido, p.Cliente, DateOnly.FromDateTime(p.Fecha), p.Total, p.Estado.ToString(),
        p.FechaCreacion, p.CreadoPor, p.FechaModificacion, p.ModificadoPor);

    public static PedidoEliminadoDto ToEliminadoDto(this Pedido p) => new(
        p.Id, p.NumeroPedido, p.Cliente, DateOnly.FromDateTime(p.Fecha), p.Total, p.Estado.ToString(),
        p.FechaEliminacion, p.EliminadoPor);
}
