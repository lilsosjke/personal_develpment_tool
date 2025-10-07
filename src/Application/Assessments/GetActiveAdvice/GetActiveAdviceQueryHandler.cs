using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Assessments;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Assessments.GetActiveAdvice;

internal sealed class GetActiveAdviceQueryHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : IQueryHandler<GetActiveAdviceQuery, List<ActiveAdviceResponse>>
{
    public async Task<Result<List<ActiveAdviceResponse>>> Handle(GetActiveAdviceQuery query, CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<List<ActiveAdviceResponse>>(UserErrors.Unauthorized());
        }

        var adviceQuery = context.GeneratedAdvice
            .Include(a => a.Assessment)
            .Where(a => a.Assessment.UserId == query.UserId && a.Status == AdviceStatus.Active);

        // Apply category filter if specified
        if (query.Category.HasValue)
        {
            adviceQuery = adviceQuery.Where(a => a.Category == query.Category.Value);
        }

        // Filter overdue if not requested
        if (!query.IncludeOverdue)
        {
            var now = DateTime.UtcNow;
            adviceQuery = adviceQuery.Where(a => !a.TaskDueDate.HasValue || a.TaskDueDate.Value >= now);
        }

        var advice = await adviceQuery
            .OrderBy(a => a.TaskDueDate ?? DateTime.MaxValue) // Prioritize items with due dates
            .ThenByDescending(a => a.GeneratedAt)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var responses = advice.Select(a => new ActiveAdviceResponse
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
            DueDate = a.TaskDueDate,
            WeekStartDate = a.Assessment.WeekStartDate,
            IsOverdue = a.TaskDueDate.HasValue && a.TaskDueDate.Value < now,
            DaysUntilDue = a.TaskDueDate.HasValue ? (int)(a.TaskDueDate.Value - now).TotalDays : int.MaxValue,
            Priority = CalculatePriority(a, now)
        }).ToList();

        return Result.Success(responses);
    }

    private static string CalculatePriority(GeneratedAdvice advice, DateTime now)
    {
        if (!advice.TaskDueDate.HasValue)
            return "Low";

        var daysUntilDue = (advice.TaskDueDate.Value - now).TotalDays;

        if (daysUntilDue < 0)
            return "Overdue";

        if (daysUntilDue <= 1)
            return "High";

        if (daysUntilDue <= 3)
            return "Medium";

        return "Low";
    }
}