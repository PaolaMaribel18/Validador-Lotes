using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ValidadorLotes.Api.Infrastructure.Csv;

namespace ValidadorLotes.Api.Common;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        (int statusCode, string title, string detail, string code) = MapearExcepcion(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Error no controlado procesando {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            _logger.LogWarning("Error de solicitud ({Code}) en {Method} {Path}: {Message}", code, httpContext.Request.Method, httpContext.Request.Path, detail);
        }

        httpContext.Response.StatusCode = statusCode;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Type = $"https://httpstatuses.com/{statusCode}",
            Instance = httpContext.Request.Path
        };
        problemDetails.Extensions["code"] = code;
        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails
        });
    }

    private static (int StatusCode, string Title, string Detail, string Code) MapearExcepcion(Exception exception)
    {
        return exception switch
        {
            CsvMalFormadoException ex => (
                StatusCodes.Status400BadRequest,
                "Archivo CSV mal formado",
                ex.Message,
                "ARCHIVO_MAL_FORMADO"),

            LimiteOrdenesExcedidoException ex => (
                StatusCodes.Status413PayloadTooLarge,
                "Límite de órdenes excedido",
                ex.Message,
                "LIMITE_ORDENES_EXCEDIDO"),

            BadHttpRequestException ex when ex.StatusCode == StatusCodes.Status413PayloadTooLarge => (
                StatusCodes.Status413PayloadTooLarge,
                "Archivo demasiado grande",
                "El archivo excede el tamaño máximo permitido.",
                "ARCHIVO_DEMASIADO_GRANDE"),

            InvalidDataException ex when ex.Message.Contains("Multipart body length limit", StringComparison.OrdinalIgnoreCase) => (
                StatusCodes.Status413PayloadTooLarge,
                "Archivo demasiado grande",
                "El archivo excede el tamaño máximo permitido.",
                "ARCHIVO_DEMASIADO_GRANDE"),

            BadHttpRequestException => (
                StatusCodes.Status400BadRequest,
                "Solicitud inválida",
                "La solicitud HTTP no tiene un formato válido.",
                "SOLICITUD_INVALIDA"),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Error interno del servidor",
                "Ocurrió un error interno al procesar la solicitud.",
                "ERROR_INTERNO")
        };
    }
}
