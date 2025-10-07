using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Application.Common;
using Domain.Assessments;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Assessments.GetAdviceHistory;

internal sealed class GetAdviceHistoryQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : IQueryHandler<GetAdviceHistoryQuery, PaginatedResponse<AdviceHistoryResponse>>
{
    public async Task<Result<PaginatedResponse<AdviceHistoryResponse>>> Handle(
        GetAdviceHistoryQuery query,
        CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<PaginatedResponse<AdviceHistoryResponse>>(UserErrors.Unauthorized());
        }

        var adviceQuery = context.GeneratedAdvice
            .Include(a => a.Assessment)
            .Where(a => a.Assessment.UserId == query.UserId);

        // Apply filters
        if (query.Status.HasValue)
        {
            adviceQuery = adviceQuery.Where(a => a.Status == query.Status.Value);
        }

        if (query.Category.HasValue)
        {
            adviceQuery = adviceQuery.Where(a => a.Category == query.Category.Value);
        }

        adviceQuery = adviceQuery.OrderByDescending(a => a.GeneratedAt);

        var totalCount = await adviceQuery.CountAsync(cancellationToken);

        var advice = await adviceQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var responses = advice.Select(a => new AdviceHistoryResponse
        {
            Id = a.Id,
            AssessmentId = a.AssessmentId,
            Type = a.Type,
            Category = a.Category,
            Title = a.Title,
            Content = a.Content,
            ActionableTask = a.ActionableTask ?? string.Empty,
            Status = a.Status,
            CreatedAt = a.GeneratedAt,
            CompletedAt = a.CompletedAt,
            DueDate = a.TaskDueDate,
            WeekStartDate = a.Assessment.WeekStartDate,
            IsOverdue = a.TaskDueDate.HasValue && a.TaskDueDate.Value < now && a.Status != AdviceStatus.Completed
        }).ToList();

        var paginatedResponse = new PaginatedResponse<AdviceHistoryResponse>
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