using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;
using Pedidos.Api.Options;
using Pedidos.Application.Auth;
using Pedidos.Application.Auth.Dtos;

namespace Pedidos.Api.Controllers;

/// <summary>Autenticación de usuarios mediante JWT.</summary>
[ApiController]
[Route("auth")]
[Produces("application/json")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    /// <summary>Valida credenciales y emite un JWT Bearer.</summary>
    /// <response code="200">Credenciales válidas, retorna el token.</response>
    /// <response code="400">Datos de entrada inválidos.</response>
    /// <response code="401">Credenciales inválidas.</response>
    /// <response code="429">Demasiados intentos de inicio de sesión.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingSettings.LoginPolicy)]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request, CancellationToken ct) =>
        Ok(await authService.LoginAsync(request, ct));

    /// <summary>Retorna la información del usuario autenticado a partir del token.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public ActionResult<UsuarioDto> Me() => Ok(new UsuarioDto(
        int.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var id) ? id : 0,
        User.FindFirst(JwtRegisteredClaimNames.Email)?.Value ?? string.Empty,
        User.FindFirst("name")?.Value ?? string.Empty,
        User.FindFirst("role")?.Value ?? string.Empty));
}
