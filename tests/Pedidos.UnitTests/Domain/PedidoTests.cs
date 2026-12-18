using FluentAssertions;
using Pedidos.Domain.Entities;
using Pedidos.Domain.Enums;
using Pedidos.Domain.Exceptions;

namespace Pedidos.UnitTests.Domain;

public class PedidoTests
{
    private static Pedido NuevoPedido(decimal total = 100m) =>
        Pedido.Crear(" ped-001 ", " Juan Perez ", new DateTime(2025, 1, 10), total, EstadoPedido.Registrado);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void Crear_ConTotalMenorOIgualACero_LanzaDomainException(decimal total)
    {
        var act = () => NuevoPedido(total);
        act.Should().Throw<DomainException>().WithMessage("*mayor a 0*");
    }

    [Fact]
    public void Crear_NormalizaNumeroYCliente()
    {
        var pedido = NuevoPedido();

        pedido.NumeroPedido.Should().Be("PED-001");
        pedido.Cliente.Should().Be("Juan Perez");
        pedido.Eliminado.Should().BeFalse();
    }

    [Fact]
    public void Crear_RedondeaTotalADosDecimales()
    {
        NuevoPedido(10.005m).Total.Should().Be(10.01m);
    }

    [Fact]
    public void Eliminar_MarcaEliminacionLogica()
    {
        var pedido = NuevoPedido();
        var fecha = new DateTime(2025, 5, 1, 0, 0, 0, DateTimeKind.Utc);

        pedido.Eliminar("admin@pedidos.com", fecha);

        pedido.Eliminado.Should().BeTrue();
        pedido.FechaEliminacion.Should().Be(fecha);
        pedido.EliminadoPor.Should().Be("admin@pedidos.com");
    }

    [Fact]
    public void Eliminar_DosVeces_LanzaDomainException()
    {
        var pedido = NuevoPedido();
        pedido.Eliminar("x", DateTime.UtcNow);

        var act = () => pedido.Eliminar("x", DateTime.UtcNow);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Actualizar_PedidoEliminado_LanzaDomainException()
    {
        var pedido = NuevoPedido();
        pedido.Eliminar("x", DateTime.UtcNow);

        var act = () => pedido.Actualizar("PED-002", "Otro", DateTime.Today, 5m, EstadoPedido.EnProceso);
        act.Should().Throw<DomainException>().WithMessage("*eliminado*");
    }

    [Fact]
    public void Restaurar_LimpiaDatosDeEliminacion()
    {
        var pedido = NuevoPedido();
        pedido.Eliminar("x", DateTime.UtcNow);

        pedido.Restaurar();

        pedido.Eliminado.Should().BeFalse();
        pedido.FechaEliminacion.Should().BeNull();
        pedido.EliminadoPor.Should().BeNull();
    }
}
