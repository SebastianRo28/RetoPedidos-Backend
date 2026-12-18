using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Pedidos.Application.Abstractions.Security;
using Pedidos.Domain.Common;

namespace Pedidos.Infrastructure.Persistence.Interceptors;


internal sealed class AuditableEntityInterceptor(ICurrentUserService currentUser, TimeProvider timeProvider) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Aplicar(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Aplicar(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    private void Aplicar(DbContext? context)
    {
        if (context is null) return;

        var ahora = timeProvider.GetUtcNow().UtcDateTime;
        var usuario = currentUser.Email ?? "sistema";

        foreach (var entry in context.ChangeTracker.Entries<AuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.FechaCreacion = ahora;
                    entry.Entity.CreadoPor = usuario;
                    break;
                case EntityState.Modified:
                    entry.Entity.FechaModificacion = ahora;
                    entry.Entity.ModificadoPor = usuario;
                    break;
            }
        }
    }
}
