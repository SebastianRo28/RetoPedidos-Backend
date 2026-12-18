namespace Pedidos.Application.Auth.Dtos;

public sealed record LoginRequest(string Email, string Password);

public sealed record UsuarioDto(int Id, string Email, string NombreCompleto, string Rol);

/// <param name="Token">JWT Bearer firmado.</param>
public sealed record LoginResponse(string Token, int ExpiresIn, string TokenType, DateTime ExpiresAt, UsuarioDto Usuario);
