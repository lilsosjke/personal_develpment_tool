using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.SelfChecks.GetLatestSelfCheck;

internal sealed class GetLatestSelfCheckQueryHandler(IApplicationDbContext context, IUserContext userContext)
    : IQueryHandler<GetLatestSelfCheckQuery, SelfCheckResponse?>
{
    public async Task<Result<SelfCheckResponse?>> Handle(
        GetLatestSelfCheckQuery query, 
        CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<SelfCheckResponse?>(UserErrors.Unauthorized());
        }

        SelfCheckResponse? latestCheck = await context.SelfChecks
            .Where(sc => sc.UserId == query.UserId)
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
            .FirstOrDefaultAsync(cancellationToken);

        return latestCheck;
    }
}
