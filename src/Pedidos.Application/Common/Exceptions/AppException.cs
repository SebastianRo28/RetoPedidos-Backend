namespace Pedidos.Application.Common.Exceptions;


public abstract class AppException(string message) : Exception(message);


public sealed class NotFoundException(string recurso, object clave)
    : AppException($"{recurso} con identificador '{clave}' no fue encontrado.");


public sealed class ConflictException(string message) : AppException(message);


public sealed class InvalidCredentialsException()
    : AppException("Credenciales inválidas.");


public sealed class ValidationException(IDictionary<string, string[]> errors)
    : AppException("Se produjeron uno o más errores de validación.")
{
    public IDictionary<string, string[]> Errors { get; } = errors;
}
