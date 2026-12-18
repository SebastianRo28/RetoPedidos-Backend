using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Pedidos.Application.Abstractions.Persistence;
using Pedidos.Application.Abstractions.Security;
using Pedidos.Application.Auth;
using Pedidos.Application.Auth.Dtos;
using Pedidos.Application.Auth.Validators;
using Pedidos.Application.Common.Exceptions;
using Pedidos.Domain.Entities;
using Pedidos.Domain.Enums;

namespace Pedidos.UnitTests.Application;

public class AuthServiceTests
{
    private readonly Mock<IUsuarioRepository> _usuarios = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<IJwtTokenGenerator> _jwt = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _sut = new AuthService(_usuarios.Object, _hasher.Object, _jwt.Object, new LoginRequestValidator(), NullLogger<AuthService>.Instance);
    }

    private static Usuario UsuarioDePrueba() =>
        Usuario.Crear("user@email.com", "Usuario", "hash", RolUsuario.User, DateTime.UtcNow);

    [Fact]
    public async Task Login_CredencialesValidas_RetornaToken()
    {
        var usuario = UsuarioDePrueba();
        _usuarios.Setup(u => u.ObtenerPorEmailAsync("user@email.com", It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
        _hasher.Setup(h => h.Verify("123456", "hash")).Returns(true);
        _jwt.Setup(j => j.Generar(usuario)).Returns(new TokenGenerado("jwt", 3600, DateTime.UtcNow.AddHours(1)));

        var result = await _sut.LoginAsync(new LoginRequest(" USER@email.com ", "123456"));

        result.Token.Should().Be("jwt");
        result.ExpiresIn.Should().Be(3600);
        result.TokenType.Should().Be("Bearer");
        result.Usuario.Rol.Should().Be("User");
    }

    [Fact]
    public async Task Login_PasswordIncorrecto_LanzaInvalidCredentials()
    {
        _usuarios.Setup(u => u.ObtenerPorEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(UsuarioDePrueba());
        _hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

        await FluentActions.Awaiting(() => _sut.LoginAsync(new LoginRequest("user@email.com", "malo")))
            .Should().ThrowAsync<InvalidCredentialsException>();
        _jwt.Verify(j => j.Generar(It.IsAny<Usuario>()), Times.Never);
    }

    [Fact]
    public async Task Login_UsuarioInexistente_VerificaHashFicticioYLanzaInvalidCredentials()
    {
        _usuarios.Setup(u => u.ObtenerPorEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((Usuario?)null);

        await FluentActions.Awaiting(() => _sut.LoginAsync(new LoginRequest("nadie@email.com", "123456")))
            .Should().ThrowAsync<InvalidCredentialsException>();

        // Se verifica contra un hash ficticio para no revelar por tiempo de respuesta si el usuario existe.
        _hasher.Verify(h => h.Verify("123456", It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task Login_DatosInvalidos_LanzaValidationException()
    {
        var ex = await FluentActions.Awaiting(() => _sut.LoginAsync(new LoginRequest("no-es-email", "")))
            .Should().ThrowAsync<ValidationException>();

        ex.Which.Errors.Keys.Should().Contain(["email", "password"]);
    }
}
