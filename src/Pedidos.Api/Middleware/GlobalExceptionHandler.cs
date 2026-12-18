using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Pedidos.Application.Common.Exceptions;
using Pedidos.Domain.Exceptions;
using Pedidos.Infrastructure.Resilience;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace Pedidos.Api.Middleware;

/// <summary>
/// Manejo global de excepciones: traduce excepciones de dominio/aplicación/infraestructura
/// a respuestas RFC 7807 (ProblemDetails) sin exponer detalles internos.
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Error de validación", exception.Message),
            DomainException => (StatusCodes.Status422UnprocessableEntity, "Regla de negocio incumplida", exception.Message),
            NotFoundException => (StatusCodes.Status404NotFound, "Recurso no encontrado", exception.Message),
            ConflictException => (StatusCodes.Status409Conflict, "Conflicto", exception.Message),
            InvalidCredentialsException => (StatusCodes.Status401Unauthorized, "No autorizado", exception.Message),
            BrokenCircuitException => (StatusCodes.Status503ServiceUnavailable, "Servicio no disponible",
                "La base de datos no está disponible temporalmente. Intente nuevamente en unos segundos."),
            TimeoutRejectedException => (StatusCodes.Status504GatewayTimeout, "Tiempo de espera agotado",
                "La operación tardó demasiado en completarse. Intente nuevamente."),
            _ when SqlTransientErrorDetector.IsTransient(exception) => (StatusCodes.Status503ServiceUnavailable, "Servicio no disponible",
                "No fue posible comunicarse con la base de datos. Intente nuevamente en unos segundos."),
            OperationCanceledException when httpContext.RequestAborted.IsCancellationRequested =>
                (499, "Solicitud cancelada", "El cliente canceló la solicitud."),
            _ => (StatusCodes.Status500InternalServerError, "Error interno del servidor",
                "Ocurrió un error inesperado. Si persiste, contacte al administrador.")
        };

        if (status >= 500)
            logger.LogError(exception, "Error no controlado procesando {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        else
            logger.LogInformation("Solicitud rechazada ({Status}): {Message}", status, exception.Message);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = $"https://httpstatuses.io/{status}",
            Instance = httpContext.Request.Path
        };

        if (exception is ValidationException validation)
            problem.Extensions["errors"] = validation.Errors;

        if (status == StatusCodes.Status500InternalServerError && environment.IsDevelopment())
            problem.Extensions["exception"] = exception.ToString();

        if (status == StatusCodes.Status503ServiceUnavailable)
        {
            var retryAfter = exception is BrokenCircuitException { RetryAfter: { } ra } ? (int)Math.Ceiling(ra.TotalSeconds) : 5;
            httpContext.Response.Headers.RetryAfter = retryAfter.ToString();
        }

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }
}
