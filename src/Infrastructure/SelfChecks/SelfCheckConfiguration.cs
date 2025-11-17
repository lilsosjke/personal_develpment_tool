using Domain.SelfChecks;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.SelfChecks;

internal sealed class SelfCheckConfiguration : IEntityTypeConfiguration<SelfCheck>
{
    public void Configure(EntityTypeBuilder<SelfCheck> builder)
    {
        builder.ToTable("self_checks");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.UserId)
            .IsRequired();

        builder.Property(s => s.CheckDate)
            .IsRequired();

        builder.Property(s => s.Mood)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(s => s.Motivation)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(s => s.Energy)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(s => s.Notes)
            .HasMaxLength(500);

        builder.Property(s => s.CreatedAt)
            .IsRequired();

        // Relationships
        builder.HasOne<User>()
            .WithMany(u => u.SelfChecks)
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Unique constraint: one self-check per user per day
        builder.HasIndex(s => new { s.UserId, s.CheckDate })
            .IsUnique();
    }
}
