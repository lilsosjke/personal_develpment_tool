using Application.Abstractions.Repositories;
using Domain.Notes;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Repositories;

internal sealed class NoteRepository(ApplicationDbContext context, ILogger<NoteRepository> logger)
    : INoteRepository
{
    public async Task<Note?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.Notes
                .SingleOrDefaultAsync(n => n.Id == id, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving note with ID {NoteId}", id);
            throw;
        }
    }

    public async Task<List<Note>> GetByUserIdAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.Notes
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving notes for user {UserId}, page {Page}, pageSize {PageSize}",
                userId, page, pageSize);
            throw;
        }
    }

    public async Task<List<Note>> SearchAsync(Guid userId, string searchTerm, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return [];

            string searchPattern = $"%{searchTerm}%";

            return await context.Notes
                .Where(n => n.UserId == userId)
                .Where(n =>
                    EF.Functions.Like(n.Title, searchPattern) ||
                    EF.Functions.Like(n.Content, searchPattern) ||
                    n.Tags.Any(tag => EF.Functions.Like(tag, searchPattern)))
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error searching notes for user {UserId} with term '{SearchTerm}'",
                userId, searchTerm);
            throw;
        }
    }

    public async Task AddAsync(Note note, CancellationToken cancellationToken = default)
    {
        try
        {
            await context.Notes.AddAsync(note, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding note with ID {NoteId}", note.Id);
            throw;
        }
    }

    public void Update(Note note)
    {
        try
        {
            context.Notes.Update(note);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating note with ID {NoteId}", note.Id);
            throw;
        }
    }

    public void Delete(Note note)
    {
        try
        {
            context.Notes.Remove(note);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting note with ID {NoteId}", note.Id);
            throw;
        }
    }
}