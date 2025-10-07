using Domain.Notes;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Notes;

internal sealed class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> builder)
    {
        builder.HasKey(static n => n.Id);

        builder.Property(static n => n.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(static n => n.Content)
            .IsRequired();

        builder.Property(static n => n.Category)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(static n => n.CreatedAt)
            .IsRequired()
            .HasConversion(static d => DateTime.SpecifyKind(d, DateTimeKind.Utc), static v => v);

        builder.Property(static n => n.UpdatedAt)
            .HasConversion(static d => d != null ? DateTime.SpecifyKind(d.Value, DateTimeKind.Utc) : d, static v => v);

        builder.Property(static n => n.Tags)
            .HasConversion(
                static tags => string.Join(',', tags),
                static value => value.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList())
            .HasMaxLength(1000);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(static n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(static n => n.UserId);
        builder.HasIndex(static n => n.Category);
        builder.HasIndex(static n => n.CreatedAt);

        // Composite index for user + category queries
        builder.HasIndex(static n => new { n.UserId, n.Category });

        // Composite index for user + created date for pagination
        builder.HasIndex(static n => new { n.UserId, n.CreatedAt });
    }
}