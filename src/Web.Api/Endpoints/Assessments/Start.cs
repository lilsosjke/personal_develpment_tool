using Application.Abstractions.Messaging;
using Application.Assessments.Start;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Assessments;

internal sealed class Start : IEndpoint
{
    public sealed class Request
    {
        public Guid UserId { get; set; }
        public DateTime WeekStartDate { get; set; }
    }

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("assessments/start", async (
            Request request,
            ICommandHandler<StartAssessmentCommand, StartAssessmentResponse> handler,
            CancellationToken cancellationToken) =>
        {
            var command = new StartAssessmentCommand
            {
                UserId = request.UserId,
                WeekStartDate = request.WeekStartDate
            };

            Result<StartAssessmentResponse> result = await handler.Handle(command, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Assessments)
        .RequireAuthorization()
        .WithSummary("Start a new weekly assessment")
        .WithDescription("Creates a new weekly assessment for the specified user and week");
    }
}