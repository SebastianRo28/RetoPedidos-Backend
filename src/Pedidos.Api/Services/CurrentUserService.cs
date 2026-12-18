using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Pedidos.Application.Abstractions.Security;

namespace Pedidos.Api.Services;

internal sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    public int? UserId => int.TryParse(User?.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id) ? id : null;
    public string? Email => User?.FindFirstValue(JwtRegisteredClaimNames.Email);
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;
}
