using Pedidos.Domain.Entities;

namespace Pedidos.Application.Abstractions.Persistence;

public interface IUsuarioRepository
{
    Task<Usuario?> ObtenerPorEmailAsync(string email, CancellationToken ct = default);
}
