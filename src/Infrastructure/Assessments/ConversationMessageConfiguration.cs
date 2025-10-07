using Domain.Assessments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Assessments;

internal sealed class ConversationMessageConfiguration : IEntityTypeConfiguration<ConversationMessage>
{
    public void Configure(EntityTypeBuilder<ConversationMessage> builder)
    {
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Type)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(m => m.Content)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(m => m.Timestamp)
            .IsRequired()
            .HasConversion(d => DateTime.SpecifyKind(d, DateTimeKind.Utc), v => v);

        builder.Property(m => m.QuestionCategory)
            .HasMaxLength(50);

        builder.Property(m => m.SequenceNumber)
            .IsRequired();

        // Relationships
        builder.HasOne<WeeklyAssessment>()
            .WithMany(a => a.Messages)
            .HasForeignKey(m => m.AssessmentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(m => m.AssessmentId);
        builder.HasIndex(m => new { m.AssessmentId, m.SequenceNumber }).IsUnique();
        builder.HasIndex(m => m.Type);
        builder.HasIndex(m => m.Timestamp);
    }
}