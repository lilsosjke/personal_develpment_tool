using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Application.Notes.Get;
using Domain.Notes;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Notes.GetById;

internal sealed class GetNoteByIdQueryHandler(IApplicationDbContext context, IUserContext userContext)
    : IQueryHandler<GetNoteByIdQuery, NoteResponse>
{
    public async Task<Result<NoteResponse>> Handle(GetNoteByIdQuery query, CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<NoteResponse>(UserErrors.Unauthorized());
        }

        NoteResponse? note = await context.Notes
            .Where(n => n.Id == query.NoteId && n.UserId == query.UserId)
            .Select(n => new NoteResponse
            {
                Id = n.Id,
                UserId = n.UserId,
                Title = n.Title,
                Content = n.Content,
                Category = n.Category,
                CreatedAt = n.CreatedAt,
                UpdatedAt = n.UpdatedAt,
                Tags = n.Tags
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (note is null)
        {
            return Result.Failure<NoteResponse>(NoteErrors.NotFound(query.NoteId));
        }

        return note;
    }
}