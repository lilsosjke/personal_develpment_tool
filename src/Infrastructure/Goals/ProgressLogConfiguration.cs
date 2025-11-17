using Domain.Goals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Goals;

internal sealed class ProgressLogConfiguration : IEntityTypeConfiguration<ProgressLog>
{
    public void Configure(EntityTypeBuilder<ProgressLog> builder)
    {
        builder.ToTable("progress_logs");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.GoalId)
            .IsRequired();

        builder.Property(p => p.UserId)
            .IsRequired();

        builder.Property(p => p.LogDate)
            .IsRequired();

        // Configure owned ProgressValue
        builder.OwnsOne(p => p.Value, valueBuilder =>
        {
            valueBuilder.Property(v => v.Type)
                .HasConversion<string>()
                .HasColumnName("progress_type")
                .IsRequired();

            valueBuilder.Property(v => v.IsCompleted)
                .HasColumnName("is_completed");

            valueBuilder.Property(v => v.PercentageCompleted)
                .HasColumnName("percentage_completed");
        });

        builder.Property(p => p.Notes)
            .HasMaxLength(500);

        builder.Property(p => p.CreatedAt)
            .IsRequired();

        // Indexes
        builder.HasIndex(p => new { p.GoalId, p.LogDate });
        builder.HasIndex(p => new { p.UserId, p.LogDate });
    }
}
