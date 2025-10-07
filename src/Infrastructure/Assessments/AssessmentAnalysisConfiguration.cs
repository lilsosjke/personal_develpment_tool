using Domain.Assessments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Text.Json;

namespace Infrastructure.Assessments;

internal sealed class AssessmentAnalysisConfiguration : IEntityTypeConfiguration<AssessmentAnalysis>
{
    public void Configure(EntityTypeBuilder<AssessmentAnalysis> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.MoodScore)
            .IsRequired()
            .HasPrecision(3, 1); // 0.0 to 10.0

        builder.Property(a => a.ConfidenceLevel)
            .IsRequired()
            .HasPrecision(3, 2); // 0.00 to 1.00

        builder.Property(a => a.ExtractedThemes)
            .IsRequired()
            .HasConversion(
                themes => JsonSerializer.Serialize(themes, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>())
            .HasColumnType("jsonb");

        builder.Property(a => a.Challenges)
            .IsRequired()
            .HasConversion(
                challenges => JsonSerializer.Serialize(challenges, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<List<IdentifiedChallenge>>(json, (JsonSerializerOptions?)null) ?? new List<IdentifiedChallenge>())
            .HasColumnType("jsonb");

        builder.Property(a => a.Achievements)
            .IsRequired()
            .HasConversion(
                achievements => JsonSerializer.Serialize(achievements, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>())
            .HasColumnType("jsonb");

        builder.Property(a => a.Sentiment)
            .IsRequired()
            .HasConversion(
                sentiment => JsonSerializer.Serialize(sentiment, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<SentimentAnalysis>(json, (JsonSerializerOptions?)null) ?? new SentimentAnalysis())
            .HasColumnType("jsonb");

        builder.Property(a => a.AnalyzedAt)
            .IsRequired()
            .HasConversion(d => DateTime.SpecifyKind(d, DateTimeKind.Utc), v => v);

        // Relationships
        builder.HasOne<WeeklyAssessment>()
            .WithOne(wa => wa.Analysis)
            .HasForeignKey<AssessmentAnalysis>(a => a.AssessmentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(a => a.AssessmentId).IsUnique();
        builder.HasIndex(a => a.MoodScore);
        builder.HasIndex(a => a.AnalyzedAt);
    }
}