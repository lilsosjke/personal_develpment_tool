using Domain.Goals;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Goals;

internal sealed class GoalConfiguration : IEntityTypeConfiguration<Goal>
{
    public void Configure(EntityTypeBuilder<Goal> builder)
    {
        builder.ToTable("goals");

        builder.HasKey(g => g.Id);

        builder.Property(g => g.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(g => g.Description)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(g => g.Category)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(g => g.Frequency)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(g => g.StartDate)
            .IsRequired();

        builder.Property(g => g.EndDate);

        builder.Property(g => g.IsActive)
            .IsRequired();

        builder.Property(g => g.CreatedAt)
            .IsRequired();

        builder.Property(g => g.UpdatedAt);

        // Relationships
        builder.HasOne<User>()
            .WithMany(u => u.Goals)
            .HasForeignKey(g => g.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(g => g.ProgressLogs)
            .WithOne(p => p.Goal)
            .HasForeignKey(p => p.GoalId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(g => new { g.UserId, g.IsActive });
        builder.HasIndex(g => g.UserId);
    }
}
