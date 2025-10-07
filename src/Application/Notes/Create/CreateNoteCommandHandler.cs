using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Notes;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Notes.Create;

internal sealed class CreateNoteCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext)
    : ICommandHandler<CreateNoteCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateNoteCommand command, CancellationToken cancellationToken)
    {
        if (userContext.UserId != command.UserId)
        {
            return Result.Failure<Guid>(UserErrors.Unauthorized());
        }

        User? user = await context.Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == command.UserId, cancellationToken);

        if (user is null)
        {
            return Result.Failure<Guid>(UserErrors.NotFound(command.UserId));
        }

        if (!NoteCategory.IsValid(command.Category))
        {
            return Result.Failure<Guid>(NoteErrors.InvalidCategory);
        }

        var note = Note.Create(
            command.UserId,
            command.Title,
            command.Content,
            command.Category,
            command.Tags);

        context.Notes.Add(note);

        await context.SaveChangesAsync(cancellationToken);

        return note.Id;
    }
}