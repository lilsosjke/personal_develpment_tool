using System.Diagnostics;

namespace Web.Api.Middleware;

/// <summary>
/// Middleware for monitoring API performance and logging slow requests
/// </summary>
public class PerformanceMonitoringMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<PerformanceMonitoringMiddleware> _logger;

    // Threshold for logging slow requests (in milliseconds)
    private const int SlowRequestThreshold = 2000;

    // Threshold for logging very slow requests (in milliseconds)
    private const int VerySlowRequestThreshold = 5000;

    public PerformanceMonitoringMiddleware(RequestDelegate next, ILogger<PerformanceMonitoringMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestPath = context.Request.Path.Value ?? "unknown";
        var requestMethod = context.Request.Method;

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            var elapsedMilliseconds = stopwatch.ElapsedMilliseconds;

            // Add performance headers for debugging
            context.Response.Headers.TryAdd("X-Response-Time", $"{elapsedMilliseconds}ms");

            // Log based on performance thresholds
            if (elapsedMilliseconds >= VerySlowRequestThreshold)
            {
                _logger.LogWarning(
                    "Very slow request: {Method} {Path} completed in {ElapsedMs}ms (Status: {StatusCode})",
                    requestMethod, requestPath, elapsedMilliseconds, context.Response.StatusCode);
            }
            else if (elapsedMilliseconds >= SlowRequestThreshold)
            {
                _logger.LogInformation(
                    "Slow request: {Method} {Path} completed in {ElapsedMs}ms (Status: {StatusCode})",
                    requestMethod, requestPath, elapsedMilliseconds, context.Response.StatusCode);
            }
            else
            {
                _logger.LogDebug(
                    "Request: {Method} {Path} completed in {ElapsedMs}ms (Status: {StatusCode})",
                    requestMethod, requestPath, elapsedMilliseconds, context.Response.StatusCode);
            }

            // Track metrics for assessment-related endpoints
            if (IsAssessmentEndpoint(requestPath))
            {
                TrackAssessmentMetrics(requestMethod, requestPath, elapsedMilliseconds, context.Response.StatusCode);
            }
        }
    }

    private static bool IsAssessmentEndpoint(string path)
    {
        return path.Contains("/assessments", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("/scoreboard", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("/advice", StringComparison.OrdinalIgnoreCase);
    }

    private void TrackAssessmentMetrics(string method, string path, long elapsedMs, int statusCode)
    {
        // Log structured data for metrics collection
        using var scope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["EndpointType"] = "Assessment",
            ["Method"] = method,
            ["Path"] = path,
            ["ElapsedMs"] = elapsedMs,
            ["StatusCode"] = statusCode,
            ["IsSlowRequest"] = elapsedMs >= SlowRequestThreshold,
            ["IsVerySlowRequest"] = elapsedMs >= VerySlowRequestThreshold
        });

        _logger.LogInformation("Assessment endpoint performance tracked");
    }
}

/// <summary>
/// Extension methods for registering performance monitoring middleware
/// </summary>
public static class PerformanceMonitoringMiddlewareExtensions
{
    public static IApplicationBuilder UsePerformanceMonitoring(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<PerformanceMonitoringMiddleware>();
    }
}