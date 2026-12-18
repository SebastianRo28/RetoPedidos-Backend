using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Polly.Registry;
using Pedidos.Application.Abstractions.Persistence;
using Pedidos.Application.Common.Exceptions;
using Pedidos.Infrastructure.Persistence.Repositories;

namespace Pedidos.Infrastructure.Persistence;

internal sealed class UnitOfWork(PedidosDbContext db, ResiliencePipelineProvider<string> pipelines)
    : ResilientRepository(pipelines), IUnitOfWork
{
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await ExecuteAsync(t => db.SaveChangesAsync(t), ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {

            throw new ConflictException("Ya existe un registro con el mismo valor único (número de pedido duplicado).");
        }
    }
}
