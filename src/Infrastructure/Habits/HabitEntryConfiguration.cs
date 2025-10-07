using Domain.Habits;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Habits;

internal sealed class HabitEntryConfiguration : IEntityTypeConfiguration<HabitEntry>
{
    public void Configure(EntityTypeBuilder<HabitEntry> builder)
    {
        builder.HasKey(he => he.Id);

        builder.Property(he => he.CompletedAt)
            .IsRequired()
            .HasConversion(d => DateTime.SpecifyKind(d, DateTimeKind.Utc), v => v);

        builder.Property(he => he.Notes)
            .HasMaxLength(500);

        builder.HasOne<Habit>()
            .WithMany()
            .HasForeignKey(he => he.HabitId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(he => he.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(he => he.HabitId);
        builder.HasIndex(he => he.UserId);
        builder.HasIndex(he => he.CompletedAt);

        // Composite index for efficient today's entry queries
        builder.HasIndex(he => new { he.HabitId, he.UserId, he.CompletedAt });
    }
}