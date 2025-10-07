using Application.Abstractions.AI;
using Application.Abstractions.Caching;
using Infrastructure.AI;
using Infrastructure.Caching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.DependencyInjection;

/// <summary>
/// Extension methods for registering performance optimization services
/// </summary>
public static class PerformanceExtensions
{
    /// <summary>
    /// Registers caching services and optimizations
    /// </summary>
    public static IServiceCollection AddPerformanceOptimizations(this IServiceCollection services)
    {
        // Register memory cache
        services.AddMemoryCache(options =>
        {
            options.SizeLimit = 1000; // Limit cache size
            options.CompactionPercentage = 0.25; // Remove 25% of items when limit is reached
        });

        // Register cache service
        services.AddSingleton<ICacheService, CacheService>();

        // Decorate AI analysis service with caching
        services.Decorate<IAIAnalysisService, CachedAIAnalysisService>();

        // Add response compression
        services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProvider>();
            options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProvider>();

            options.MimeTypes = new[]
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
        });

        // Configure Brotli compression
        services.Configure<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProviderOptions>(options =>
        {
            options.Level = System.IO.Compression.CompressionLevel.Fastest;
        });

        // Configure Gzip compression
        services.Configure<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProviderOptions>(options =>
        {
            options.Level = System.IO.Compression.CompressionLevel.Fastest;
        });

        return services;
    }

    /// <summary>
    /// Registers database performance optimizations
    /// </summary>
    public static IServiceCollection AddDatabaseOptimizations(this IServiceCollection services)
    {
        // Configure Entity Framework for better performance
        services.AddDbContextPool<Infrastructure.Database.ApplicationDbContext>((serviceProvider, options) =>
        {
            // Enable query splitting for better performance with multiple includes
            options.UseSplitQuery();

            // Enable sensitive data logging only in development
            var environment = serviceProvider.GetService<IWebHostEnvironment>();
            if (environment?.IsDevelopment() == true)
            {
                options.EnableSensitiveDataLogging();
            }

            // Configure query tracking behavior
            options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
        });

        return services;
    }

    /// <summary>
    /// Configures HTTP client optimizations
    /// </summary>
    public static IServiceCollection AddHttpClientOptimizations(this IServiceCollection services)
    {
        services.ConfigureHttpClientDefaults(builder =>
        {
            builder.ConfigureHttpClient(client =>
            {
                // Set reasonable timeouts
                client.Timeout = TimeSpan.FromSeconds(30);

                // Enable compression
                client.DefaultRequestHeaders.AcceptEncoding.ParseAdd("gzip, deflate, br");
            });

            // Configure connection pooling
            builder.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                MaxConnectionsPerServer = 10,
                UseCookies = false // Disable cookies for API clients
            });
        });

        return services;
    }
}