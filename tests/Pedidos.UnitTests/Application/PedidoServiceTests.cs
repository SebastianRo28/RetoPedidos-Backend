using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Pedidos.Application.Abstractions.Persistence;
using Pedidos.Application.Abstractions.Security;
using Pedidos.Application.Common.Exceptions;
using Pedidos.Application.Pedidos;
using Pedidos.Application.Pedidos.Dtos;
using Pedidos.Application.Pedidos.Validators;
using Pedidos.Domain.Entities;
using Pedidos.Domain.Enums;

namespace Pedidos.UnitTests.Application;

public class PedidoServiceTests
{
    private readonly Mock<IPedidoRepository> _repo = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<ICurrentUserService> _user = new();
    private readonly PedidoService _sut;

    public PedidoServiceTests()
    {
        _user.SetupGet(u => u.Email).Returns("user@email.com");
        _sut = new PedidoService(
            _repo.Object, _uow.Object, _user.Object, TimeProvider.System,
            new CrearPedidoRequestValidator(), new ActualizarPedidoRequestValidator(), new PedidoQueryParamsValidator(),
            NullLogger<PedidoService>.Instance);
    }

    private static CrearPedidoRequest Request(decimal total = 250.75m, string numero = "PED-010", string estado = "Registrado") =>
        new(numero, "Juan Perez", new DateOnly(2025, 1, 10), total, estado);

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public async Task Crear_TotalMenorOIgualACero_LanzaValidationException(decimal total)
    {
        var act = () => _sut.CrearAsync(Request(total));

        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().ContainKey("total");
        _repo.Verify(r => r.Agregar(It.IsAny<Pedido>()), Times.Never);
    }

    [Fact]
    public async Task Crear_NumeroDuplicado_LanzaConflictException()
    {
        _repo.Setup(r => r.ExisteNumeroAsync("PED-010", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var act = () => _sut.CrearAsync(Request(numero: "ped-010"));

        await act.Should().ThrowAsync<ConflictException>().WithMessage("*PED-010*");
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("Inexistente")]
    [InlineData("99")]
    [InlineData("")]
    public async Task Crear_EstadoInvalido_LanzaValidationException(string estado)
    {
        var act = () => _sut.CrearAsync(Request(estado: estado));

        (await act.Should().ThrowAsync<ValidationException>()).Which.Errors.Should().ContainKey("estado");
    }

    [Fact]
    public async Task Crear_DatosValidos_PersisteYRetornaDto()
    {
        Pedido? agregado = null;
        _repo.Setup(r => r.Agregar(It.IsAny<Pedido>())).Callback<Pedido>(p => agregado = p);

        var dto = await _sut.CrearAsync(Request(estado: "enproceso"));

        agregado.Should().NotBeNull();
        dto.NumeroPedido.Should().Be("PED-010");
        dto.Estado.Should().Be(nameof(EstadoPedido.EnProceso));
        dto.Fecha.Should().Be(new DateOnly(2025, 1, 10));
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Obtener_Inexistente_LanzaNotFoundException()
    {
        _repo.Setup(r => r.ObtenerPorIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Pedido?)null);

        await FluentActions.Awaiting(() => _sut.ObtenerPorIdAsync(99)).Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Actualizar_NumeroDeOtroPedido_LanzaConflictException()
    {
        var existente = Pedido.Crear("PED-010", "Juan", new DateTime(2025, 1, 1), 10m, EstadoPedido.Registrado);
        _repo.Setup(r => r.ObtenerPorIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(existente);
        _repo.Setup(r => r.ExisteNumeroAsync("PED-002", 1, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var act = () => _sut.ActualizarAsync(1, new ActualizarPedidoRequest("PED-002", "Juan", new DateOnly(2025, 1, 1), 10m, "Registrado"));

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Eliminar_RealizaEliminacionLogicaConUsuarioActual()
    {
        var pedido = Pedido.Crear("PED-010", "Juan", new DateTime(2025, 1, 1), 10m, EstadoPedido.Registrado);
        _repo.Setup(r => r.ObtenerPorIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(pedido);

        await _sut.EliminarAsync(1);

        pedido.Eliminado.Should().BeTrue();
        pedido.EliminadoPor.Should().Be("user@email.com");
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null, "PED-001")]
    [InlineData("PED-008", "PED-009")]
    [InlineData("PED-999", "PED-1000")]
    public async Task SiguienteNumero_IncrementaElUltimo(string? ultimo, string esperado)
    {
        _repo.Setup(r => r.ObtenerUltimoNumeroAsync("PED-", It.IsAny<CancellationToken>())).ReturnsAsync(ultimo);

        var result = await _sut.ObtenerSiguienteNumeroAsync();

        result.NumeroPedido.Should().Be(esperado);
    }

    [Fact]
    public async Task Listar_ParametrosInvalidos_LanzaValidationException()
    {
        var act = () => _sut.ListarAsync(new PedidoQueryParams { Page = 0, PageSize = 1000, SortBy = "x" });

        var errors = (await act.Should().ThrowAsync<ValidationException>()).Which.Errors;
        errors.Keys.Should().Contain(["page", "pageSize", "sortBy"]);
    }
}
