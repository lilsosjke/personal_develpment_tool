using Domain.Notes;

namespace Application.Abstractions.Repositories;

public interface INoteRepository
{
    Task<Note?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<Note>> GetByUserIdAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<List<Note>> SearchAsync(Guid userId, string searchTerm, CancellationToken cancellationToken = default);
    Task AddAsync(Note note, CancellationToken cancellationToken = default);
    void Update(Note note);
    void Delete(Note note);
}