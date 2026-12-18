using System.Globalization;
using FluentValidation;
using Microsoft.Extensions.Logging;
using Pedidos.Application.Abstractions.Persistence;
using Pedidos.Application.Abstractions.Security;
using Pedidos.Application.Common.Exceptions;
using Pedidos.Application.Common.Models;
using Pedidos.Application.Common.Validation;
using Pedidos.Application.Pedidos.Dtos;
using Pedidos.Domain.Entities;
using Pedidos.Domain.Enums;

namespace Pedidos.Application.Pedidos;


internal sealed class PedidoService(
    IPedidoRepository pedidos,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    TimeProvider timeProvider,
    IValidator<CrearPedidoRequest> crearValidator,
    IValidator<ActualizarPedidoRequest> actualizarValidator,
    IValidator<PedidoQueryParams> queryValidator,
    ILogger<PedidoService> logger) : IPedidoService
{
    internal const string PrefijoNumero = "PED-";

    public async Task<PagedResult<PedidoDto>> ListarAsync(PedidoQueryParams query, CancellationToken ct = default)
    {
        await queryValidator.ValidateOrThrowAsync(query, ct);

        var filtro = new PedidoFiltro(
            query.Page,
            query.PageSize,
            string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            string.IsNullOrWhiteSpace(query.Estado) ? null : Enum.Parse<EstadoPedido>(query.Estado, true),
            query.FechaDesde?.ToDateTime(TimeOnly.MinValue),
            query.FechaHasta?.ToDateTime(TimeOnly.MaxValue),
            string.IsNullOrWhiteSpace(query.SortBy) ? "fecha" : query.SortBy,
            !string.Equals(query.SortDir, "asc", StringComparison.OrdinalIgnoreCase));

        var (items, total) = await pedidos.ListarAsync(filtro, ct);
        return new PagedResult<PedidoDto>(items.Select(p => p.ToDto()).ToList(), filtro.Page, filtro.PageSize, total);
    }

    public async Task<PedidoDto> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        var pedido = await pedidos.ObtenerPorIdAsync(id, ct) ?? throw new NotFoundException("Pedido", id);
        return pedido.ToDto();
    }

    public async Task<PedidoDto> CrearAsync(CrearPedidoRequest request, CancellationToken ct = default)
    {
        await crearValidator.ValidateOrThrowAsync(request, ct);
        await AsegurarNumeroUnicoAsync(request.NumeroPedido, null, ct);

        var pedido = Pedido.Crear(
            request.NumeroPedido,
            request.Cliente,
            request.Fecha.ToDateTime(TimeOnly.MinValue),
            request.Total,
            ParseEstado(request.Estado));

        pedidos.Agregar(pedido);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Pedido {PedidoId} ({NumeroPedido}) creado por {Usuario}", pedido.Id, pedido.NumeroPedido, currentUser.Email);
        return pedido.ToDto();
    }

    public async Task<PedidoDto> ActualizarAsync(int id, ActualizarPedidoRequest request, CancellationToken ct = default)
    {
        await actualizarValidator.ValidateOrThrowAsync(request, ct);

        var pedido = await pedidos.ObtenerPorIdAsync(id, ct) ?? throw new NotFoundException("Pedido", id);
        await AsegurarNumeroUnicoAsync(request.NumeroPedido, id, ct);

        pedido.Actualizar(
            request.NumeroPedido,
            request.Cliente,
            request.Fecha.ToDateTime(TimeOnly.MinValue),
            request.Total,
            ParseEstado(request.Estado));

        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Pedido {PedidoId} actualizado por {Usuario}", id, currentUser.Email);
        return pedido.ToDto();
    }

    public async Task EliminarAsync(int id, CancellationToken ct = default)
    {
        var pedido = await pedidos.ObtenerPorIdAsync(id, ct) ?? throw new NotFoundException("Pedido", id);

        pedido.Eliminar(currentUser.Email, timeProvider.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Pedido {PedidoId} eliminado lógicamente por {Usuario}", id, currentUser.Email);
    }

    public async Task<PedidoDto> RestaurarAsync(int id, CancellationToken ct = default)
    {
        var pedido = await pedidos.ObtenerEliminadoPorIdAsync(id, ct) ?? throw new NotFoundException("Pedido eliminado", id);

        pedido.Restaurar();
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Pedido {PedidoId} restaurado por {Usuario}", id, currentUser.Email);
        return pedido.ToDto();
    }

    public async Task<IReadOnlyList<PedidoEliminadoDto>> ListarEliminadosAsync(CancellationToken ct = default)
    {
        var eliminados = await pedidos.ListarEliminadosAsync(ct);
        return eliminados.Select(p => p.ToEliminadoDto()).ToList();
    }

    public Task<ResumenPedidosDto> ObtenerResumenAsync(CancellationToken ct = default) =>
        pedidos.ObtenerResumenAsync(ct);

    public async Task<SiguienteNumeroDto> ObtenerSiguienteNumeroAsync(CancellationToken ct = default)
    {
        var ultimo = await pedidos.ObtenerUltimoNumeroAsync(PrefijoNumero, ct);
        var siguiente = 1;

        if (ultimo is not null &&
            int.TryParse(ultimo.AsSpan(PrefijoNumero.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var n))
        {
            siguiente = n + 1;
        }


        string candidato;
        do
        {
            candidato = $"{PrefijoNumero}{siguiente++:D3}";
        } while (await pedidos.ExisteNumeroAsync(candidato, null, ct));

        return new SiguienteNumeroDto(candidato);
    }

    private async Task AsegurarNumeroUnicoAsync(string numeroPedido, int? excluirId, CancellationToken ct)
    {
        var normalizado = numeroPedido.Trim().ToUpperInvariant();
        if (await pedidos.ExisteNumeroAsync(normalizado, excluirId, ct))
            throw new ConflictException($"Ya existe un pedido con el número '{normalizado}'.");
    }

    private static EstadoPedido ParseEstado(string estado) => Enum.Parse<EstadoPedido>(estado, ignoreCase: true);
}
