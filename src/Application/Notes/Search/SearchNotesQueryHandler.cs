using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Application.Notes.Get;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Notes.Search;

internal sealed class SearchNotesQueryHandler(IApplicationDbContext context, IUserContext userContext)
    : IQueryHandler<SearchNotesQuery, GetNotesResponse>
{
    public async Task<Result<GetNotesResponse>> Handle(SearchNotesQuery query, CancellationToken cancellationToken)
    {
        if (query.UserId != userContext.UserId)
        {
            return Result.Failure<GetNotesResponse>(UserErrors.Unauthorized());
        }

        if (string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            return new GetNotesResponse
            {
                Notes = [],
                TotalCount = 0,
                Page = query.Page,
                PageSize = query.PageSize
            };
        }

        string searchPattern = $"%{query.SearchTerm}%";

        IQueryable<Domain.Notes.Note> notesQuery = context.Notes
            .Where(note => note.UserId == query.UserId)
            .Where(note =>
                EF.Functions.Like(note.Title, searchPattern) ||
                EF.Functions.Like(note.Content, searchPattern) ||
                note.Tags.Any(tag => EF.Functions.Like(tag, searchPattern)));

        // Apply category filter if provided
        if (!string.IsNullOrEmpty(query.Category))
        {
            notesQuery = notesQuery.Where(note => note.Category == query.Category);
        }

        // Optimize pagination by running count and data queries in parallel
        var searchTasks = Task.WhenAll(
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

        var searchResults = await searchTasks;
        int totalCount = searchResults[0];
        List<NoteResponse> notes = searchResults[1];

        return new GetNotesResponse
        {
            Notes = notes,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }
}