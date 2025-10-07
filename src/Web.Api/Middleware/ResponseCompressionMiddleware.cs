using System.IO.Compression;
using System.Text;

namespace Web.Api.Middleware;

/// <summary>
/// Middleware for compressing API responses to reduce bandwidth usage
/// </summary>
public class ResponseCompressionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ResponseCompressionMiddleware> _logger;

    // Content types that should be compressed
    private static readonly HashSet<string> CompressibleContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/json",
        "text/json",
        "text/plain",
        "text/html",
        "text/xml",
        "application/xml",
        "text/css",
        "application/javascript",
        "text/javascript"
    };

    // Minimum response size to compress (in bytes)
    private const int MinimumCompressionSize = 1024;

    public ResponseCompressionMiddleware(RequestDelegate next, ILogger<ResponseCompressionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Check if client accepts compression
        var acceptEncoding = context.Request.Headers.AcceptEncoding.ToString();
        var supportsGzip = acceptEncoding.Contains("gzip", StringComparison.OrdinalIgnoreCase);
        var supportsBrotli = acceptEncoding.Contains("br", StringComparison.OrdinalIgnoreCase);

        if (!supportsGzip && !supportsBrotli)
        {
            await _next(context);
            return;
        }

        // Store original response stream
        var originalResponseStream = context.Response.Body;

        try
        {
            using var responseBuffer = new MemoryStream();
            context.Response.Body = responseBuffer;

            // Execute the next middleware
            await _next(context);

            // Check if response should be compressed
            if (ShouldCompress(context, responseBuffer.Length))
            {
                await CompressResponseAsync(context, responseBuffer, originalResponseStream, supportsBrotli, supportsGzip);
            }
            else
            {
                // Copy uncompressed response
                responseBuffer.Seek(0, SeekOrigin.Begin);
                await responseBuffer.CopyToAsync(originalResponseStream);
            }
        }
        finally
        {
            context.Response.Body = originalResponseStream;
        }
    }

    private static bool ShouldCompress(HttpContext context, long responseLength)
    {
        // Don't compress if already compressed
        if (context.Response.Headers.ContainsKey("Content-Encoding"))
        {
            return false;
        }

        // Don't compress small responses
        if (responseLength < MinimumCompressionSize)
        {
            return false;
        }

        // Only compress specific content types
        var contentType = context.Response.ContentType;
        if (string.IsNullOrEmpty(contentType))
        {
            return false;
        }

        // Extract media type (remove charset and other parameters)
        var mediaType = contentType.Split(';')[0].Trim();
        return CompressibleContentTypes.Contains(mediaType);
    }

    private async Task CompressResponseAsync(
        HttpContext context,
        MemoryStream responseBuffer,
        Stream originalResponseStream,
        bool supportsBrotli,
        bool supportsGzip)
    {
        responseBuffer.Seek(0, SeekOrigin.Begin);

        Stream compressionStream;
        string encodingType;

        // Prefer Brotli over Gzip for better compression
        if (supportsBrotli)
        {
            compressionStream = new BrotliStream(originalResponseStream, CompressionLevel.Fastest);
            encodingType = "br";
        }
        else
        {
            compressionStream = new GZipStream(originalResponseStream, CompressionLevel.Fastest);
            encodingType = "gzip";
        }

        try
        {
            // Set compression headers
            context.Response.Headers.ContentEncoding = encodingType;
            context.Response.Headers.Remove("Content-Length"); // Let the server calculate compressed length

            // Compress and write response
            await responseBuffer.CopyToAsync(compressionStream);
            await compressionStream.FlushAsync();

            _logger.LogDebug("Compressed response using {Encoding} from {OriginalSize} to approximately {CompressedSize} bytes",
                encodingType, responseBuffer.Length, "calculated by server");
        }
        finally
        {
            await compressionStream.DisposeAsync();
        }
    }
}

/// <summary>
/// Extension methods for registering response compression middleware
/// </summary>
public static class ResponseCompressionMiddlewareExtensions
{
    public static IApplicationBuilder UseCustomResponseCompression(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<ResponseCompressionMiddleware>();
    }
}