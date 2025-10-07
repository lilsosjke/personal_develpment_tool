using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Notes;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Notes.Delete;

internal sealed class DeleteNoteCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : ICommandHandler<DeleteNoteCommand>
{
    public async Task<Result> Handle(DeleteNoteCommand command, CancellationToken cancellationToken)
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

        note.Raise(new NoteDeletedDomainEvent(note.Id, note.UserId));

        context.Notes.Remove(note);

        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}