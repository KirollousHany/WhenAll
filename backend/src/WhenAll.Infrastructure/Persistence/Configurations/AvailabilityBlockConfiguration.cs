using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhenAll.Domain.Entities;

namespace WhenAll.Infrastructure.Persistence.Configurations;

public sealed class AvailabilityBlockConfiguration : IEntityTypeConfiguration<AvailabilityBlock>
{
    public void Configure(EntityTypeBuilder<AvailabilityBlock> builder)
    {
        builder.ToTable("AvailabilityBlocks", t =>
        {
            t.HasCheckConstraint(
                "CK_AvailabilityBlocks_StartMinute",
                "[StartMinute] >= 0 AND [StartMinute] <= 1410 AND [StartMinute] % 30 = 0");
        });

        builder.HasKey(b => b.Id);

        builder.Property(b => b.Date).IsRequired();
        builder.Property(b => b.StartMinute).IsRequired();

        builder.HasIndex(b => new { b.ParticipantId, b.Date, b.StartMinute }).IsUnique();
    }
}
