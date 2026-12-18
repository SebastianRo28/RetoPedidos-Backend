using Pedidos.Domain.Common;
using Pedidos.Domain.Enums;
using Pedidos.Domain.Exceptions;

namespace Pedidos.Domain.Entities;


public sealed class Usuario : Entity
{
    public const int EmailMaxLength = 150;
    public const int NombreMaxLength = 150;

    public string Email { get; private set; } = string.Empty;
    public string NombreCompleto { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public RolUsuario Rol { get; private set; }
    public bool Activo { get; private set; }
    public DateTime FechaCreacion { get; private set; }

    private Usuario() { }

    public static Usuario Crear(string email, string nombreCompleto, string passwordHash, RolUsuario rol, DateTime fechaCreacionUtc)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("El email es obligatorio.");
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("El hash de la contraseña es obligatorio.");

        return new Usuario
        {
            Email = email.Trim().ToLowerInvariant(),
            NombreCompleto = nombreCompleto.Trim(),
            PasswordHash = passwordHash,
            Rol = rol,
            Activo = true,
            FechaCreacion = fechaCreacionUtc
        };
    }
}
