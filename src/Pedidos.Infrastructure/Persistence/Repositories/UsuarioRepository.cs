using Microsoft.EntityFrameworkCore;
using Polly.Registry;
using Pedidos.Application.Abstractions.Persistence;
using Pedidos.Domain.Entities;

namespace Pedidos.Infrastructure.Persistence.Repositories;

internal sealed class UsuarioRepository(PedidosDbContext db, ResiliencePipelineProvider<string> pipelines)
    : ResilientRepository(pipelines), IUsuarioRepository
{
    public Task<Usuario?> ObtenerPorEmailAsync(string email, CancellationToken ct = default) =>
        ExecuteAsync(t => db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, t), ct);
}
