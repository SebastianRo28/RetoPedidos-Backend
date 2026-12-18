using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pedidos.Domain.Entities;
using Pedidos.Infrastructure.Persistence.Seed;

namespace Pedidos.Infrastructure.Persistence.Configurations;

internal sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).UseIdentityColumn();

        builder.Property(u => u.Email).HasColumnType("varchar(150)").HasMaxLength(Usuario.EmailMaxLength).IsRequired();
        builder.HasIndex(u => u.Email).IsUnique().HasDatabaseName("UX_Usuarios_Email");

        builder.Property(u => u.NombreCompleto).HasColumnType("varchar(150)").HasMaxLength(Usuario.NombreMaxLength).IsRequired();
        builder.Property(u => u.PasswordHash).HasColumnType("varchar(255)").IsRequired();
        builder.Property(u => u.Rol).HasConversion<string>().HasColumnType("varchar(20)").IsRequired();
        builder.Property(u => u.Activo).HasDefaultValue(true).IsRequired();
        builder.Property(u => u.FechaCreacion).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();

        builder.HasData(SeedData.Usuarios);
    }
}
