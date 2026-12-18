using Microsoft.EntityFrameworkCore;
using Polly.Registry;
using Pedidos.Application.Abstractions.Persistence;
using Pedidos.Application.Pedidos.Dtos;
using Pedidos.Domain.Entities;
using Pedidos.Domain.Enums;

namespace Pedidos.Infrastructure.Persistence.Repositories;

internal sealed class PedidoRepository(PedidosDbContext db, ResiliencePipelineProvider<string> pipelines)
    : ResilientRepository(pipelines), IPedidoRepository
{
    public Task<Pedido?> ObtenerPorIdAsync(int id, CancellationToken ct = default) =>
        ExecuteAsync(t => db.Pedidos.FirstOrDefaultAsync(p => p.Id == id, t), ct);

    public Task<Pedido?> ObtenerEliminadoPorIdAsync(int id, CancellationToken ct = default) =>
        ExecuteAsync(t => db.Pedidos.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.Id == id && p.Eliminado, t), ct);

    public Task<(IReadOnlyList<Pedido> Items, int Total)> ListarAsync(PedidoFiltro filtro, CancellationToken ct = default) =>
        ExecuteAsync(async t =>
        {
            var query = db.Pedidos.AsNoTracking();

            if (filtro.Search is { } search)
                query = query.Where(p => p.NumeroPedido.Contains(search) || p.Cliente.Contains(search));
            if (filtro.Estado is { } estado)
                query = query.Where(p => p.Estado == estado);
            if (filtro.FechaDesde is { } desde)
                query = query.Where(p => p.Fecha >= desde);
            if (filtro.FechaHasta is { } hasta)
                query = query.Where(p => p.Fecha <= hasta);

            var total = await query.CountAsync(t);

            var items = await Ordenar(query, filtro.SortBy, filtro.Descending)
                .Skip((filtro.Page - 1) * filtro.PageSize)
                .Take(filtro.PageSize)
                .ToListAsync(t);

            return ((IReadOnlyList<Pedido>)items, total);
        }, ct);

    public Task<IReadOnlyList<Pedido>> ListarEliminadosAsync(CancellationToken ct = default) =>
        ExecuteAsync<IReadOnlyList<Pedido>>(async t => await db.Pedidos.IgnoreQueryFilters().AsNoTracking()
            .Where(p => p.Eliminado)
            .OrderByDescending(p => p.FechaEliminacion)
            .ToListAsync(t), ct);

    public Task<bool> ExisteNumeroAsync(string numeroPedido, int? excluirId = null, CancellationToken ct = default) =>
        ExecuteAsync(t => db.Pedidos.IgnoreQueryFilters()
            .AnyAsync(p => p.NumeroPedido == numeroPedido && (excluirId == null || p.Id != excluirId), t), ct);

    public Task<string?> ObtenerUltimoNumeroAsync(string prefijo, CancellationToken ct = default) =>
        ExecuteAsync(t => db.Pedidos.IgnoreQueryFilters().AsNoTracking()
            .Where(p => p.NumeroPedido.StartsWith(prefijo))
            .OrderByDescending(p => p.NumeroPedido.Length)
            .ThenByDescending(p => p.NumeroPedido)
            .Select(p => p.NumeroPedido)
            .FirstOrDefaultAsync(t), ct);

    public Task<ResumenPedidosDto> ObtenerResumenAsync(CancellationToken ct = default) =>
        ExecuteAsync(async t =>
        {
            var grupos = await db.Pedidos.AsNoTracking()
                .GroupBy(p => p.Estado)
                .Select(g => new { Estado = g.Key, Cantidad = g.Count(), Monto = g.Sum(p => p.Total) })
                .ToListAsync(t);

            var porEstado = Enum.GetValues<EstadoPedido>()
                .Select(e =>
                {
                    var g = grupos.FirstOrDefault(x => x.Estado == e);
                    return new EstadoResumenDto(e.ToString(), g?.Cantidad ?? 0, g?.Monto ?? 0m);
                })
                .ToList();

            var cantidad = porEstado.Sum(x => x.Cantidad);
            var monto = porEstado.Sum(x => x.Monto);
            var promedio = cantidad == 0 ? 0m : decimal.Round(monto / cantidad, 2);

            return new ResumenPedidosDto(cantidad, monto, promedio, porEstado);
        }, ct);

    public void Agregar(Pedido pedido) => db.Pedidos.Add(pedido);

    private static IQueryable<Pedido> Ordenar(IQueryable<Pedido> query, string sortBy, bool desc) =>
        (sortBy.ToLowerInvariant(), desc) switch
        {
            ("numeropedido", false) => query.OrderBy(p => p.NumeroPedido),
            ("numeropedido", true) => query.OrderByDescending(p => p.NumeroPedido),
            ("cliente", false) => query.OrderBy(p => p.Cliente).ThenBy(p => p.Id),
            ("cliente", true) => query.OrderByDescending(p => p.Cliente).ThenByDescending(p => p.Id),
            ("total", false) => query.OrderBy(p => p.Total).ThenBy(p => p.Id),
            ("total", true) => query.OrderByDescending(p => p.Total).ThenByDescending(p => p.Id),
            ("estado", false) => query.OrderBy(p => p.Estado).ThenBy(p => p.Id),
            ("estado", true) => query.OrderByDescending(p => p.Estado).ThenByDescending(p => p.Id),
            (_, false) => query.OrderBy(p => p.Fecha).ThenBy(p => p.Id),
            (_, true) => query.OrderByDescending(p => p.Fecha).ThenByDescending(p => p.Id)
        };
}
