using Application.Abstractions.Data;
using Domain.Assessments;
using Domain.Habits;
using Domain.Notes;
using Domain.Todos;
using Domain.Users;
using Infrastructure.DomainEvents;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Infrastructure.Database;

public sealed class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options,
    IDomainEventsDispatcher domainEventsDispatcher)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<User> Users { get; set; }

    public DbSet<TodoItem> TodoItems { get; set; }

    public DbSet<Note> Notes { get; set; }

    public DbSet<Habit> Habits { get; set; }

    public DbSet<HabitEntry> HabitEntries { get; set; }

    public DbSet<WeeklyAssessment> WeeklyAssessments { get; set; }

    public DbSet<ConversationMessage> ConversationMessages { get; set; }

    public DbSet<AssessmentAnalysis> AssessmentAnalyses { get; set; }

    public DbSet<GeneratedAdvice> GeneratedAdvice { get; set; }

    DbSet<WeeklyAssessment> IApplicationDbContext.WeeklyAssessments => throw new NotImplementedException();

    DbSet<ConversationMessage> IApplicationDbContext.ConversationMessages => throw new NotImplementedException();

    DbSet<AssessmentAnalysis> IApplicationDbContext.AssessmentAnalyses => throw new NotImplementedException();

    DbSet<GeneratedAdvice> IApplicationDbContext.GeneratedAdvice => throw new NotImplementedException();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        modelBuilder.HasDefaultSchema(Schemas.Default);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // When should you publish domain events?
        //
        // 1. BEFORE calling SaveChangesAsync
        //     - domain events are part of the same transaction
        //     - immediate consistency
        // 2. AFTER calling SaveChangesAsync
        //     - domain events are a separate transaction
        //     - eventual consistency
        //     - handlers can fail

        int result = await base.SaveChangesAsync(cancellationToken);

        await PublishDomainEventsAsync();

        return result;
    }

    private async Task PublishDomainEventsAsync()
    {
        var domainEvents = ChangeTracker
            .Entries<Entity>()
            .Select(entry => entry.Entity)
            .SelectMany(entity =>
            {
                List<IDomainEvent> domainEvents = entity.DomainEvents;

                entity.ClearDomainEvents();

                return domainEvents;
            })
            .ToList();

        await domainEventsDispatcher.DispatchAsync(domainEvents);
    }
}
