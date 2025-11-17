using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.SelfChecks;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.SelfChecks.GetSelfCheckHistory;

internal sealed class GetSelfCheckHistoryQueryHandler(IApplicationDbContext context, IUserContext userContext)
    : IQueryHandler<GetSelfCheckHistoryQuery, List<SelfCheckResponse>>
{
    public async Task<Result<List<SelfCheckResponse>>> Handle(
        GetSelfCheckHistoryQuery query,
        CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<List<SelfCheckResponse>>(UserErrors.Unauthorized());
        }

        IQueryable<SelfCheck> checksQuery = context.SelfChecks
            .Where(sc => sc.UserId == query.UserId);

        if (query.StartDate.HasValue)
        {
            checksQuery = checksQuery.Where(sc => sc.CheckDate >= query.StartDate.Value);
        }

        if (query.EndDate.HasValue)
        {
            checksQuery = checksQuery.Where(sc => sc.CheckDate <= query.EndDate.Value);
        }

        List<SelfCheckResponse> checks = await checksQuery
            .OrderByDescending(sc => sc.CheckDate)
            .Select(sc => new SelfCheckResponse
            {
                Id = sc.Id,
                CheckDate = sc.CheckDate,
                Mood = sc.Mood,
                Motivation = sc.Motivation,
                Energy = sc.Energy,
                Notes = sc.Notes
            })
            .ToListAsync(cancellationToken);

        return checks;
    }
}
