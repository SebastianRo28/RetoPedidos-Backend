using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Pedidos.Api.Extensions;
using Pedidos.Api.Options;
using Pedidos.Application.Common.Models;
using Pedidos.Application.Pedidos;
using Pedidos.Application.Pedidos.Dtos;

namespace Pedidos.Api.Controllers;

/// <summary>CRUD de pedidos. Requiere un usuario autenticado.</summary>
[ApiController]
[Route("api/pedidos")]
[Authorize]
[EnableRateLimiting(RateLimitingSettings.ApiPolicy)]
[Produces("application/json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
public sealed class PedidosController(IPedidoService pedidoService) : ControllerBase
{
    /// <summary>Lista pedidos con paginación, búsqueda, filtros y ordenamiento.</summary>
    /// <remarks>Ejemplo: GET /api/pedidos?page=1&amp;pageSize=10&amp;search=juan&amp;estado=Registrado&amp;sortBy=total&amp;sortDir=desc</remarks>
    [HttpGet]
    [ProducesResponseType<PagedResult<PedidoDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<PedidoDto>>> Listar([FromQuery] PedidoQueryParams query, CancellationToken ct) =>
        Ok(await pedidoService.ListarAsync(query, ct));

    /// <summary>Obtiene un pedido por su identificador.</summary>
    [HttpGet("{id:int}", Name = nameof(ObtenerPorId))]
    [ProducesResponseType<PedidoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PedidoDto>> ObtenerPorId(int id, CancellationToken ct) =>
        Ok(await pedidoService.ObtenerPorIdAsync(id, ct));

    /// <summary>Crea un nuevo pedido.</summary>
    /// <response code="201">Pedido creado.</response>
    /// <response code="400">Datos inválidos (p. ej. total menor o igual a 0).</response>
    /// <response code="409">El número de pedido ya existe.</response>
    [HttpPost]
    [ProducesResponseType<PedidoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PedidoDto>> Crear([FromBody] CrearPedidoRequest request, CancellationToken ct)
    {
        var creado = await pedidoService.CrearAsync(request, ct);
        return CreatedAtRoute(nameof(ObtenerPorId), new { id = creado.Id }, creado);
    }

    /// <summary>Actualiza un pedido existente.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType<PedidoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PedidoDto>> Actualizar(int id, [FromBody] ActualizarPedidoRequest request, CancellationToken ct) =>
        Ok(await pedidoService.ActualizarAsync(id, request, ct));

    /// <summary>Elimina lógicamente un pedido.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        await pedidoService.EliminarAsync(id, ct);
        return NoContent();
    }

    /// <summary>Resumen de pedidos activos (totales y distribución por estado).</summary>
    [HttpGet("resumen")]
    [ProducesResponseType<ResumenPedidosDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ResumenPedidosDto>> Resumen(CancellationToken ct) =>
        Ok(await pedidoService.ObtenerResumenAsync(ct));

    /// <summary>Sugiere el siguiente número de pedido disponible (formato PED-###).</summary>
    [HttpGet("siguiente-numero")]
    [ProducesResponseType<SiguienteNumeroDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SiguienteNumeroDto>> SiguienteNumero(CancellationToken ct) =>
        Ok(await pedidoService.ObtenerSiguienteNumeroAsync(ct));

    /// <summary>Lista los pedidos eliminados lógicamente. Solo rol Admin.</summary>
    [HttpGet("eliminados")]
    [Authorize(Policy = ServiceCollectionExtensions.AdminPolicy)]
    [ProducesResponseType<IReadOnlyList<PedidoEliminadoDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<PedidoEliminadoDto>>> Eliminados(CancellationToken ct) =>
        Ok(await pedidoService.ListarEliminadosAsync(ct));

    /// <summary>Restaura un pedido eliminado lógicamente. Solo rol Admin.</summary>
    [HttpPatch("{id:int}/restaurar")]
    [Authorize(Policy = ServiceCollectionExtensions.AdminPolicy)]
    [ProducesResponseType<PedidoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PedidoDto>> Restaurar(int id, CancellationToken ct) =>
        Ok(await pedidoService.RestaurarAsync(id, ct));
}
