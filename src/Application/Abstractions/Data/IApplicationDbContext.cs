using Domain.Assessments;
using Domain.Habits;
using Domain.Notes;
using Domain.Todos;
using Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Application.Abstractions.Data;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<TodoItem> TodoItems { get; }
    DbSet<Note> Notes { get; }
    DbSet<Habit> Habits { get; }
    DbSet<HabitEntry> HabitEntries { get; }
    DbSet<WeeklyAssessment> WeeklyAssessments { get; }
    DbSet<ConversationMessage> ConversationMessages { get; }
    DbSet<AssessmentAnalysis> AssessmentAnalyses { get; }
    DbSet<GeneratedAdvice> GeneratedAdvice { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
