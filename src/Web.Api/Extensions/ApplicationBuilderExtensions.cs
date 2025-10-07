using Web.Api.Middleware;

namespace Web.Api.Extensions;

public static class ApplicationBuilderExtensions
{
    public static IApplicationBuilder UseSwaggerWithUi(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI();

        return app;
    }

    public static IApplicationBuilder UseAssessmentErrorHandling(this WebApplication app)
    {
        // Add global exception handling
        app.UseMiddleware<GlobalExceptionMiddleware>();

        // Add assessment-specific logging
        app.UseMiddleware<AssessmentLoggingMiddleware>();

        return app;
    }
}
