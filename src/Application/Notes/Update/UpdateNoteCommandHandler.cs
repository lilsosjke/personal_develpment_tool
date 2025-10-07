using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Notes;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Notes.Update;

internal sealed class UpdateNoteCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : ICommandHandler<UpdateNoteCommand>
{
    public async Task<Result> Handle(UpdateNoteCommand command, CancellationToken cancellationToken)
    {
        if (userContext.UserId != command.UserId)
        {
            return Result.Failure(UserErrors.Unauthorized());
        }

        Note? note = await context.Notes
            .SingleOrDefaultAsync(n => n.Id == command.NoteId && n.UserId == command.UserId, cancellationToken);

        if (note is null)
        {
            return Result.Failure(NoteErrors.NotFound(command.NoteId));
        }

        if (!NoteCategory.IsValid(command.Category))
        {
            return Result.Failure(NoteErrors.InvalidCategory);
        }

        note.Update(
            command.Title,
            command.Content,
            command.Category,
            command.Tags);

        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}