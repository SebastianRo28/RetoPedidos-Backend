using Pedidos.Application.Common.Models;
using Pedidos.Application.Pedidos.Dtos;

namespace Pedidos.Application.Pedidos;

public interface IPedidoService
{
    Task<PagedResult<PedidoDto>> ListarAsync(PedidoQueryParams query, CancellationToken ct = default);
    Task<PedidoDto> ObtenerPorIdAsync(int id, CancellationToken ct = default);
    Task<PedidoDto> CrearAsync(CrearPedidoRequest request, CancellationToken ct = default);
    Task<PedidoDto> ActualizarAsync(int id, ActualizarPedidoRequest request, CancellationToken ct = default);
    Task EliminarAsync(int id, CancellationToken ct = default);
    Task<PedidoDto> RestaurarAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<PedidoEliminadoDto>> ListarEliminadosAsync(CancellationToken ct = default);
    Task<ResumenPedidosDto> ObtenerResumenAsync(CancellationToken ct = default);
    Task<SiguienteNumeroDto> ObtenerSiguienteNumeroAsync(CancellationToken ct = default);
}
