using FluentValidation;
using Microsoft.Extensions.Logging;
using Pedidos.Application.Abstractions.Persistence;
using Pedidos.Application.Abstractions.Security;
using Pedidos.Application.Auth.Dtos;
using Pedidos.Application.Common.Exceptions;
using Pedidos.Application.Common.Validation;

namespace Pedidos.Application.Auth;

internal sealed class AuthService(
    IUsuarioRepository usuarios,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator tokenGenerator,
    IValidator<LoginRequest> validator,
    ILogger<AuthService> logger) : IAuthService
{

    private const string DummyHash = "$2a$11$H4zg252BWn4RrDXQ6j24NO7grj/Q2zb2eH0LE.tETTb0UIQQOb2gG";

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await validator.ValidateOrThrowAsync(request, ct);

        var email = request.Email.Trim().ToLowerInvariant();
        var usuario = await usuarios.ObtenerPorEmailAsync(email, ct);

        var passwordValido = passwordHasher.Verify(request.Password, usuario?.PasswordHash ?? DummyHash);

        if (usuario is null || !usuario.Activo || !passwordValido)
        {
            logger.LogWarning("Intento de inicio de sesión fallido para {Email}", email);
            throw new InvalidCredentialsException();
        }

        var token = tokenGenerator.Generar(usuario);
        logger.LogInformation("Usuario {UserId} ({Email}) inició sesión", usuario.Id, usuario.Email);

        return new LoginResponse(
            token.Token,
            token.ExpiresIn,
            "Bearer",
            token.ExpiraEnUtc,
            new UsuarioDto(usuario.Id, usuario.Email, usuario.NombreCompleto, usuario.Rol.ToString()));
    }
}
