using System.Diagnostics;
using System.Text.Json;

namespace Web.Api.Middleware;

public sealed class AssessmentLoggingMiddleware(RequestDelegate next, ILogger<AssessmentLoggingMiddleware> logger)
{
    private static readonly string[] AssessmentPaths =
    [
        "/assessments",
        "/advice"
    ];

    public async Task InvokeAsync(HttpContext context)
    {
        if (!ShouldLog(context.Request.Path))
        {
            await next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        var requestId = Guid.NewGuid().ToString();

        // Add request ID to response headers
        context.Response.Headers.Append("X-Request-ID", requestId);

        // Log request start
        LogRequestStart(context, requestId);

        try
        {
            await next(context);

            stopwatch.Stop();
            LogRequestComplete(context, requestId, stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            LogRequestError(context, requestId, stopwatch.ElapsedMilliseconds, ex);
            throw;
        }
    }

    private static bool ShouldLog(PathString path)
    {
        return AssessmentPaths.Any(assessmentPath =>
            path.Value?.StartsWith(assessmentPath, StringComparison.OrdinalIgnoreCase) == true);
    }

    private void LogRequestStart(HttpContext context, string requestId)
    {
        var request = context.Request;

        logger.LogInformation(
            "Assessment API Request Started: {Method} {Path} | RequestId: {RequestId} | UserId: {UserId}",
            request.Method,
            request.Path,
            requestId,
            GetUserId(context));
    }

    private void LogRequestComplete(HttpContext context, string requestId, long elapsedMs)
    {
        var request = context.Request;
        var response = context.Response;

        logger.LogInformation(
            "Assessment API Request Completed: {Method} {Path} | RequestId: {RequestId} | StatusCode: {StatusCode} | Duration: {Duration}ms | UserId: {UserId}",
            request.Method,
            request.Path,
            requestId,
            response.StatusCode,
            elapsedMs,
            GetUserId(context));

        // Log slow requests
        if (elapsedMs > 5000) // 5 seconds
        {
            logger.LogWarning(
                "Slow Assessment API Request: {Method} {Path} | RequestId: {RequestId} | Duration: {Duration}ms",
                request.Method,
                request.Path,
                requestId,
                elapsedMs);
        }
    }

    private void LogRequestError(HttpContext context, string requestId, long elapsedMs, Exception ex)
    {
        var request = context.Request;

        logger.LogError(ex,
            "Assessment API Request Failed: {Method} {Path} | RequestId: {RequestId} | Duration: {Duration}ms | UserId: {UserId} | Error: {ErrorMessage}",
            request.Method,
            request.Path,
            requestId,
            elapsedMs,
            GetUserId(context),
            ex.Message);
    }

    private static string? GetUserId(HttpContext context)
    {
        return context.User?.FindFirst("sub")?.Value ??
               context.User?.FindFirst("userId")?.Value ??
               context.Request.Query["userId"].FirstOrDefault();
    }
}