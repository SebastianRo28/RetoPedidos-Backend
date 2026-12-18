using Pedidos.Application.Pedidos.Dtos;
using Pedidos.Domain.Entities;

namespace Pedidos.Application.Abstractions.Persistence;

/// <summary>Puerto de persistencia para el agregado Pedido.</summary>
public interface IPedidoRepository
{
    Task<Pedido?> ObtenerPorIdAsync(int id, CancellationToken ct = default);
    Task<Pedido?> ObtenerEliminadoPorIdAsync(int id, CancellationToken ct = default);
    Task<(IReadOnlyList<Pedido> Items, int Total)> ListarAsync(PedidoFiltro filtro, CancellationToken ct = default);
    Task<IReadOnlyList<Pedido>> ListarEliminadosAsync(CancellationToken ct = default);
    Task<bool> ExisteNumeroAsync(string numeroPedido, int? excluirId = null, CancellationToken ct = default);
    Task<string?> ObtenerUltimoNumeroAsync(string prefijo, CancellationToken ct = default);
    Task<ResumenPedidosDto> ObtenerResumenAsync(CancellationToken ct = default);

    void Agregar(Pedido pedido);
}
