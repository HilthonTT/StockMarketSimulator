using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Users.Domain.Entities;

namespace Modules.Users.Infrastructure.Database.Configurations;

internal sealed class RecoveryCodeConfiguration : IEntityTypeConfiguration<RecoveryCode>
{
    public void Configure(EntityTypeBuilder<RecoveryCode> builder)
    {
        builder.HasKey(x => x.Id);

        // SHA-256 as 64 lower-case hex characters.
        builder.Property(x => x.CodeHash).HasMaxLength(64);

        builder.HasIndex(x => new { x.UserId, x.CodeHash }).IsUnique();

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
    }
}
