using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Application.Common;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Assessments.GetHistory;

internal sealed class GetAssessmentHistoryQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : IQueryHandler<GetAssessmentHistoryQuery, PaginatedResponse<AssessmentHistoryResponse>>
{
    public async Task<Result<PaginatedResponse<AssessmentHistoryResponse>>> Handle(
        GetAssessmentHistoryQuery query,
        CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<PaginatedResponse<AssessmentHistoryResponse>>(UserErrors.Unauthorized());
        }

        var assessmentsQuery = context.WeeklyAssessments
            .Include(a => a.Messages)
            .Include(a => a.Analysis)
            .Include(a => a.Advice)
            .Where(a => a.UserId == query.UserId)
            .OrderByDescending(a => a.WeekStartDate);

        var totalCount = await assessmentsQuery.CountAsync(cancellationToken);

        var assessments = await assessmentsQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        var responses = assessments.Select(assessment => new AssessmentHistoryResponse
        {
            Id = assessment.Id,
            WeekStartDate = assessment.WeekStartDate,
            WeekEndDate = assessment.WeekStartDate.AddDays(6),
            Status = assessment.Status,
            CreatedAt = assessment.CreatedAt,
            CompletedAt = assessment.CompletedAt,
            MoodScore = assessment.Analysis?.MoodScore,
            ExtractedThemes = assessment.Analysis?.ExtractedThemes ?? [],
            AdviceCount = assessment.Advice.Count,
            MessageCount = assessment.Messages.Count
        }).ToList();

        var paginatedResponse = new PaginatedResponse<AssessmentHistoryResponse>
        {
            Items = responses,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling((double)totalCount / query.PageSize)
        };

        return Result.Success(paginatedResponse);
    }
}