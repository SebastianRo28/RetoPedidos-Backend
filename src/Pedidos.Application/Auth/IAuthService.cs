using Pedidos.Application.Auth.Dtos;

namespace Pedidos.Application.Auth;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
}
