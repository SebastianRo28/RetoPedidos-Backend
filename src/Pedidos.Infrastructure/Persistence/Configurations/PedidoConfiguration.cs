using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pedidos.Domain.Entities;
using Pedidos.Domain.Enums;
using Pedidos.Infrastructure.Persistence.Seed;

namespace Pedidos.Infrastructure.Persistence.Configurations;

internal sealed class PedidoConfiguration : IEntityTypeConfiguration<Pedido>
{
    public void Configure(EntityTypeBuilder<Pedido> builder)
    {
        builder.ToTable("Pedidos", t =>
        {
            t.HasCheckConstraint("CK_Pedidos_Total_Positivo", "[Total] > 0");
            t.HasCheckConstraint("CK_Pedidos_Estado",
                $"[Estado] IN ({string.Join(", ", Enum.GetNames<EstadoPedido>().Select(e => $"'{e}'"))})");
        });

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).UseIdentityColumn();

        builder.Property(p => p.NumeroPedido).HasColumnType("varchar(50)").HasMaxLength(Pedido.NumeroPedidoMaxLength).IsRequired();
        builder.HasIndex(p => p.NumeroPedido).IsUnique().HasDatabaseName("UX_Pedidos_NumeroPedido");

        builder.Property(p => p.Cliente).HasColumnType("varchar(150)").HasMaxLength(Pedido.ClienteMaxLength).IsRequired();
        builder.Property(p => p.Fecha).HasColumnType("datetime").IsRequired();
        builder.Property(p => p.Total).HasColumnType("decimal(10,2)").HasPrecision(10, 2).IsRequired();
        builder.Property(p => p.Estado).HasConversion<string>().HasColumnType("varchar(50)").HasMaxLength(50).IsRequired();

        // Eliminación lógica
        builder.Property(p => p.Eliminado).HasDefaultValue(false).IsRequired();
        builder.Property(p => p.FechaEliminacion).HasColumnType("datetime2");
        builder.Property(p => p.EliminadoPor).HasColumnType("varchar(150)");
        builder.HasQueryFilter(p => !p.Eliminado);

        // Auditoría
        builder.Property(p => p.FechaCreacion).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();
        builder.Property(p => p.CreadoPor).HasColumnType("varchar(150)");
        builder.Property(p => p.FechaModificacion).HasColumnType("datetime2");
        builder.Property(p => p.ModificadoPor).HasColumnType("varchar(150)");

        builder.HasIndex(p => new { p.Eliminado, p.Fecha }).HasDatabaseName("IX_Pedidos_Eliminado_Fecha");
        builder.HasIndex(p => p.Estado).HasDatabaseName("IX_Pedidos_Estado");

        builder.HasData(SeedData.Pedidos);
    }
}
