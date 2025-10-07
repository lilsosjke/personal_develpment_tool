using Domain.Habits;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Habits;

internal sealed class HabitConfiguration : IEntityTypeConfiguration<Habit>
{
    public void Configure(EntityTypeBuilder<Habit> builder)
    {
        builder.HasKey(static h => h.Id);

        builder.Property(static h => h.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(static h => h.Description)
            .HasMaxLength(500);

        builder.Property(static h => h.Frequency)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(static h => h.StartDate)
            .IsRequired()
            .HasConversion(static d => DateTime.SpecifyKind(d, DateTimeKind.Utc), static v => v);

        builder.Property(static h => h.CreatedAt)
            .IsRequired()
            .HasConversion(static d => DateTime.SpecifyKind(d, DateTimeKind.Utc), static v => v);

        builder.Property(static h => h.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(static h => h.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(static h => h.UserId);
        builder.HasIndex(static h => h.IsActive);
        builder.HasIndex(static h => h.StartDate);

        // Composite index for active habits by user
        builder.HasIndex(static h => new { h.UserId, h.IsActive });
    }
}