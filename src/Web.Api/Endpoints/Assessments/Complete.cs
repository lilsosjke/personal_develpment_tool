using Application.Abstractions.Messaging;
using Application.Assessments.Complete;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Assessments;

internal sealed class Complete : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("assessments/{assessmentId:guid}/complete", async (
            Guid assessmentId,
            Guid userId,
            ICommandHandler<CompleteAssessmentCommand, CompleteAssessmentResponse> handler,
            CancellationToken cancellationToken) =>
        {
            var command = new CompleteAssessmentCommand
            {
                AssessmentId = assessmentId,
                UserId = userId
            };

            Result<CompleteAssessmentResponse> result = await handler.Handle(command, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Assessments)
        .RequireAuthorization()
        .WithSummary("Complete an assessment")
        .WithDescription("Triggers AI analysis and advice generation for a completed assessment conversation");
    }
}