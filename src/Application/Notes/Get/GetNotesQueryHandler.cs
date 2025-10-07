using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Notes.Get;

internal sealed class GetNotesQueryHandler(IApplicationDbContext context, IUserContext userContext)
    : IQueryHandler<GetNotesQuery, GetNotesResponse>
{
    public async Task<Result<GetNotesResponse>> Handle(GetNotesQuery query, CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<GetNotesResponse>(UserErrors.Unauthorized());
        }

        IQueryable<Domain.Notes.Note> notesQuery = context.Notes
            .Where(note => note.UserId == query.UserId);

        // Apply category filter if provided
        if (!string.IsNullOrEmpty(query.Category))
        {
            notesQuery = notesQuery.Where(note => note.Category == query.Category);
        }

        // Optimize pagination by running count and data queries in parallel
        var paginationTasks = Task.WhenAll(
            notesQuery.CountAsync(cancellationToken),
            notesQuery
                .OrderByDescending(note => note.CreatedAt)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(note => new NoteResponse
                {
                    Id = note.Id,
                    Title = note.Title,
                    Content = note.Content,
                    Category = note.Category,
                    CreatedAt = note.CreatedAt,
                    UpdatedAt = note.UpdatedAt,
                    Tags = note.Tags
                })
                .ToListAsync(cancellationToken)
        );

        var paginationResults = await paginationTasks;
        int totalCount = paginationResults[0];
        List<NoteResponse> notes = paginationResults[1];

        return new GetNotesResponse
        {
            Notes = notes,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }
}