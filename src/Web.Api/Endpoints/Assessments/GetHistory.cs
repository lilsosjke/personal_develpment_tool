using Application.Abstractions.Messaging;
using Application.Assessments.GetHistory;
using Application.Common;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Assessments;

internal sealed class GetHistory : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("assessments/history", async (
            Guid userId,
            int page,
            int pageSize,
            IQueryHandler<GetAssessmentHistoryQuery, PaginatedResponse<AssessmentHistoryResponse>> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetAssessmentHistoryQuery(userId, page, pageSize);

            Result<PaginatedResponse<AssessmentHistoryResponse>> result = await handler.Handle(query, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Assessments)
        .RequireAuthorization()
        .WithSummary("Get assessment history")
        .WithDescription("Retrieves paginated history of past assessment sessions");
    }
}