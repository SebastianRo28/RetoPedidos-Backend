using Pedidos.Domain.Entities;

namespace Pedidos.Application.Abstractions.Security;

public sealed record TokenGenerado(string Token, int ExpiresIn, DateTime ExpiraEnUtc);

public interface IJwtTokenGenerator
{
    TokenGenerado Generar(Usuario usuario);
}
