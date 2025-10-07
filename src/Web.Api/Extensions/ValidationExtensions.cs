using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using SharedKernel;

namespace Web.Api.Extensions;

public static class ValidationExtensions
{
    public static IServiceCollection AddAssessmentValidation(this IServiceCollection services)
    {
        // Register all validators from the Application assembly
        services.AddValidatorsFromAssemblyContaining<Application.Assessments.Start.StartAssessmentCommandValidator>();

        // Configure validation behavior
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(x => x.Value?.Errors.Count > 0)
                    .SelectMany(x => x.Value!.Errors.Select(e => new ValidationError(
                        x.Key,
                        e.ErrorMessage)))
                    .ToArray();

                var validationError = new ValidationError(errors.Cast<Error>().ToArray());

                var problemDetails = new ValidationProblemDetails(context.ModelState)
                {
                    Title = "Validation Error",
                    Detail = "One or more validation errors occurred",
                    Status = 400,
                    Instance = context.HttpContext.Request.Path
                };

                return new BadRequestObjectResult(problemDetails);
            };
        });

        return services;
    }

    public static async Task<Result<T>> ValidateAsync<T>(this IValidator<T> validator, T instance)
    {
        var validationResult = await validator.ValidateAsync(instance);

        if (validationResult.IsValid)
        {
            return Result.Success(instance);
        }

        var errors = validationResult.Errors
            .Select(error => Error.Failure($"Validation.{error.PropertyName}", error.ErrorMessage))
            .ToArray();

        return Result.Failure<T>(new ValidationError(errors));
    }

    public static IResult ToValidationProblem(this ValidationError validationError, HttpContext context)
    {
        var problemDetails = new ValidationProblemDetails
        {
            Title = "Validation Error",
            Detail = validationError.Description,
            Status = 400,
            Instance = context.Request.Path,
            Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1"
        };

        // Add individual field errors
        foreach (var error in validationError.Errors)
        {
            var propertyName = ExtractPropertyName(error.Code);
            if (!problemDetails.Errors.ContainsKey(propertyName))
            {
                problemDetails.Errors[propertyName] = [];
            }
            problemDetails.Errors[propertyName] = [error.Description];
        }

        // Add correlation ID
        problemDetails.Extensions["correlationId"] = Guid.NewGuid().ToString();
        problemDetails.Extensions["timestamp"] = DateTime.UtcNow;

        return Results.BadRequest(problemDetails);
    }

    private static string ExtractPropertyName(string errorCode)
    {
        // Extract property name from error code like "Validation.PropertyName"
        var parts = errorCode.Split('.');
        return parts.Length > 1 ? parts[1] : "General";
    }
}

public sealed record ValidationError(string PropertyName, string ErrorMessage);