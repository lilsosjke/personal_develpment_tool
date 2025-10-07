using Domain.Assessments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Assessments;

internal sealed class GeneratedAdviceConfiguration : IEntityTypeConfiguration<GeneratedAdvice>
{
    public void Configure(EntityTypeBuilder<GeneratedAdvice> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Type)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(a => a.Category)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(a => a.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(a => a.Content)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(a => a.ActionableTask)
            .HasMaxLength(500);

        builder.Property(a => a.TaskDueDate)
            .HasConversion(d => d != null ? DateTime.SpecifyKind(d.Value, DateTimeKind.Utc) : d, v => v);

        builder.Property(a => a.Status)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(a => a.GeneratedAt)
            .IsRequired()
            .HasConversion(d => DateTime.SpecifyKind(d, DateTimeKind.Utc), v => v);

        builder.Property(a => a.CompletedAt)
            .HasConversion(d => d != null ? DateTime.SpecifyKind(d.Value, DateTimeKind.Utc) : d, v => v);

        // Relationships
        builder.HasOne<WeeklyAssessment>()
            .WithMany(wa => wa.Advice)
            .HasForeignKey(a => a.AssessmentId)
            .OnDelete(DeleteBehavior.Cascade);



        // Indexes
        builder.HasIndex(a => a.AssessmentId);
        builder.HasIndex(a => a.Status);
        builder.HasIndex(a => a.Category);
        builder.HasIndex(a => a.TaskDueDate);
        builder.HasIndex(a => a.GeneratedAt);
        builder.HasIndex(a => new { a.Status, a.TaskDueDate }); // For overdue queries
    }
}