using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using System.Text.Json;
using TS.Result;

namespace ERPServer.WebAPI.Middlewares;
public class ExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ExceptionHandler> _logger;

    public ExceptionHandler(ILogger<ExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        Result<string> errorResult;

        httpContext.Response.ContentType = "application/json";
        httpContext.Response.StatusCode = 500;

        // Backend konsoluna mutlaka yaz (500 sebebini görmek için)
        _logger.LogError(exception, "Unhandled Exception: {Message} | Type: {Type}",
            exception.Message, exception.GetType().Name);

        if (exception.GetType() == typeof(ValidationException))
        {
            httpContext.Response.StatusCode = 403;

            errorResult = Result<string>.Failure(403, ((ValidationException)exception).Errors.Select(s => s.PropertyName).ToList());

            await httpContext.Response.WriteAsync(JsonSerializer.Serialize(errorResult));

            return true;
        }

        // Daha detaylı hata mesajı (development için)
        var errorMessage = exception.Message;
        if (exception.InnerException != null)
        {
            errorMessage += $" | Inner: {exception.InnerException.Message}";
        }
        errorMessage += $" | Type: {exception.GetType().Name}";
        if (!string.IsNullOrEmpty(exception.StackTrace))
        {
            var stackTraceLines = exception.StackTrace.Split('\n').Take(3);
            errorMessage += $" | Stack: {string.Join(" | ", stackTraceLines)}";
        }

        errorResult = Result<string>.Failure(errorMessage);

        await httpContext.Response.WriteAsync(JsonSerializer.Serialize(errorResult));

        return true;
    }
}
