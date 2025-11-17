using Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Users;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(static u => u.Id);

        builder.HasIndex(static u => u.Email).IsUnique();

        // Navigation properties
        builder.HasMany(static u => u.Goals)
            .WithOne()
            .HasForeignKey(static g => g.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(static u => u.ProgressLogs)
            .WithOne()
            .HasForeignKey(static p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(static u => u.SelfChecks)
            .WithOne()
            .HasForeignKey(static s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
