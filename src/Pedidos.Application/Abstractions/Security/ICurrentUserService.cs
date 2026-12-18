namespace Pedidos.Application.Abstractions.Security;


public interface ICurrentUserService
{
    int? UserId { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
}
