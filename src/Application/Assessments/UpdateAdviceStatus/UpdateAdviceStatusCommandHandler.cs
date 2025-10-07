using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Assessments;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Assessments.UpdateAdviceStatus;

internal sealed class UpdateAdviceStatusCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : ICommandHandler<UpdateAdviceStatusCommand>
{
    public async Task<Result> Handle(UpdateAdviceStatusCommand command, CancellationToken cancellationToken)
    {
        if (userContext.UserId != command.UserId)
        {
            return Result.Failure(UserErrors.Unauthorized());
        }

        var advice = await context.GeneratedAdvice
            .Include(a => a.Assessment)
            .SingleOrDefaultAsync(a => a.Id == command.AdviceId, cancellationToken);

        if (advice is null)
        {
            return Result.Failure(AIAnalysisErrors.AdviceGenerationFailed);
        }

        if (advice.Assessment.UserId != command.UserId)
        {
            return Result.Failure(UserErrors.Unauthorized());
        }

        // Update advice status
        switch (command.Status)
        {
            case AdviceStatus.Completed:
                advice.MarkAsCompleted();
                break;
            case AdviceStatus.Dismissed:
                advice.Dismiss();
                break;
            default:
                return Result.Failure(Error.Problem("Advice.InvalidStatus", "Invalid advice status provided"));
        }

        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}