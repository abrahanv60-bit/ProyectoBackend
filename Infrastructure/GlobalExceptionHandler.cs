using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Backend.Infrastructure;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = MapException(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
            _logger.LogError(exception, "Error no controlado en {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        else
            _logger.LogWarning(exception, "Error controlado ({StatusCode}) en {Method} {Path}: {Detail}", statusCode, httpContext.Request.Method, httpContext.Request.Path, detail);

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        // Mantiene compatibilidad con clientes del proyecto que leen la propiedad 'mensaje'
        problemDetails.Extensions["mensaje"] = detail;
        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }

    private static (int StatusCode, string Title, string Detail) MapException(Exception exception)
    {
        if (exception is DbUpdateConcurrencyException)
        {
            return (
                StatusCodes.Status409Conflict,
                "Conflicto de concurrencia",
                "El recurso fue modificado por otra operación simultánea. Intenta nuevamente.");
        }

        if (exception is DbUpdateException dbEx)
        {
            if (dbEx.InnerException is PostgresException pgEx)
            {
                return pgEx.SqlState switch
                {
                    PostgresErrorCodes.UniqueViolation => (
                        StatusCodes.Status409Conflict,
                        "Registro duplicado",
                        "Ya existe un registro con los mismos datos únicos."),
                    PostgresErrorCodes.ForeignKeyViolation => (
                        StatusCodes.Status409Conflict,
                        "Violación de integridad referencial",
                        "La operación hace referencia a un registro inexistente o que aún está siendo utilizado."),
                    PostgresErrorCodes.CheckViolation => (
                        StatusCodes.Status400BadRequest,
                        "Restricción de validación incumplida",
                        "Uno o más valores enviados no cumplen las reglas de validación del dominio."),
                    PostgresErrorCodes.InvalidTextRepresentation => (
                        StatusCodes.Status400BadRequest,
                        "Formato de datos inválido",
                        "El formato de uno de los campos (por ejemplo, JSON) no es válido."),
                    _ => (
                        StatusCodes.Status400BadRequest,
                        "Error al persistir datos",
                        "No se pudo completar la operación en la base de datos.")
                };
            }

            return (
                StatusCodes.Status400BadRequest,
                "Error al guardar cambios",
                "No se pudieron guardar los cambios solicitados.");
        }

        if (exception is JsonException)
        {
            return (
                StatusCodes.Status400BadRequest,
                "JSON inválido",
                "El contenido JSON enviado tiene un formato inválido.");
        }

        if (exception is ArgumentException argEx)
        {
            return (
                StatusCodes.Status400BadRequest,
                "Argumento inválido",
                argEx.Message);
        }

        return (
            StatusCodes.Status500InternalServerError,
            "Error interno del servidor",
            "Ocurrió un error inesperado al procesar la solicitud.");
    }
}
