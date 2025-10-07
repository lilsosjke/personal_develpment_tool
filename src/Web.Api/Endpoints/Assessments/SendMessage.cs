using Application.Abstractions.Messaging;
using Application.Assessments.SendMessage;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Assessments;

internal sealed class SendMessage : IEndpoint
{
    public sealed class Request
    {
        public string Message { get; set; } = string.Empty;
    }

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("assessments/{assessmentId:guid}/message", async (
            Guid assessmentId,
            Guid userId,
            Request request,
            ICommandHandler<SendMessageCommand, SendMessageResponse> handler,
            CancellationToken cancellationToken) =>
        {
            var command = new SendMessageCommand
            {
                AssessmentId = assessmentId,
                UserId = userId,
                Message = request.Message
            };

            Result<SendMessageResponse> result = await handler.Handle(command, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Assessments)
        .RequireAuthorization()
        .WithSummary("Send a message in the assessment conversation")
        .WithDescription("Sends a user message to the chatbot and receives the bot's response");
    }
}