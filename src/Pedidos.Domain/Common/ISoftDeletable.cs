namespace Pedidos.Domain.Common;

public interface ISoftDeletable
{
    bool Eliminado { get; }
    DateTime? FechaEliminacion { get; }
    string? EliminadoPor { get; }
}
