using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Budgeting.Domain.Entities;

namespace Modules.Budgeting.Infrastructure.Database.Configurations;

internal sealed class ProgressRewardConfiguration : IEntityTypeConfiguration<ProgressReward>
{
    public void Configure(EntityTypeBuilder<ProgressReward> builder)
    {
        builder.HasKey(x => new { x.UserId, x.Day, x.Code });

        builder.Property(x => x.Code).HasMaxLength(50);
    }
}
