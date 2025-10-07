using Application.Abstractions.Messaging;
using Application.Assessments.GetAdviceHistory;
using Application.Common;
using Domain.Assessments;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Assessments;

internal sealed class GetAdviceHistory : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("advice/history", async (
            Guid userId,
            AdviceStatus? status,
            AdviceCategory? category,
            int page,
            int pageSize,
            IQueryHandler<GetAdviceHistoryQuery, PaginatedResponse<AdviceHistoryResponse>> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new GetAdviceHistoryQuery(userId, status, category, page, pageSize);

            Result<PaginatedResponse<AdviceHistoryResponse>> result = await handler.Handle(query, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Assessments)
        .RequireAuthorization()
        .WithSummary("Get advice history")
        .WithDescription("Retrieves paginated history of advice with optional filtering by status and category");
    }
}