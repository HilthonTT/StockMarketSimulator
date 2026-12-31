using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Users.Domain.Entities;

namespace Modules.Users.Infrastructure.Database.Configurations;

internal sealed class PasswordResetTokenConfiguration : IEntityTypeConfiguration<PasswordResetToken>
{
    public void Configure(EntityTypeBuilder<PasswordResetToken> builder)
    {
        builder.HasKey(x => x.Id);

        // SHA-256 as 64 lower-case hex characters.
        builder.Property(x => x.TokenHash).HasMaxLength(64);

        builder.HasIndex(x => x.TokenHash).IsUnique();

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
    }
}
