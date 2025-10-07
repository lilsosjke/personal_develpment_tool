using Domain.Assessments;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Assessments;

internal sealed class WeeklyAssessmentConfiguration : IEntityTypeConfiguration<WeeklyAssessment>
{
    public void Configure(EntityTypeBuilder<WeeklyAssessment> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.WeekStartDate)
            .IsRequired()
            .HasConversion(d => DateTime.SpecifyKind(d, DateTimeKind.Utc), v => v);

        builder.Property(a => a.CreatedAt)
            .IsRequired()
            .HasConversion(d => DateTime.SpecifyKind(d, DateTimeKind.Utc), v => v);

        builder.Property(a => a.CompletedAt)
            .HasConversion(d => d != null ? DateTime.SpecifyKind(d.Value, DateTimeKind.Utc) : d, v => v);

        builder.Property(a => a.Status)
            .IsRequired()
            .HasConversion<int>();

        // Relationships
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.Messages)
            .WithOne()
            .HasForeignKey(m => m.AssessmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.Analysis)
            .WithOne()
            .HasForeignKey<AssessmentAnalysis>(aa => aa.AssessmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.Advice)
            .WithOne()
            .HasForeignKey(ga => ga.AssessmentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(a => a.UserId);
        builder.HasIndex(a => new { a.UserId, a.WeekStartDate }).IsUnique();
        builder.HasIndex(a => a.Status);
        builder.HasIndex(a => a.CreatedAt);
    }
}