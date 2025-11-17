using Domain.Goals;
using Domain.SelfChecks;
using Domain.Todos;
using Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Application.Abstractions.Data;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<TodoItem> TodoItems { get; }
    DbSet<Goal> Goals { get; }
    DbSet<ProgressLog> ProgressLogs { get; }
    DbSet<SelfCheck> SelfChecks { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
