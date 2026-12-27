using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhenAll.Domain.Entities;

namespace WhenAll.Infrastructure.Persistence.Configurations;

public sealed class ParticipantConfiguration : IEntityTypeConfiguration<Participant>
{
    public void Configure(EntityTypeBuilder<Participant> builder)
    {
        builder.ToTable("Participants");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.DisplayName)
            .IsRequired()
            .HasMaxLength(Participant.MaxNameLength);

        builder.Property(p => p.NormalizedName)
            .IsRequired()
            .HasMaxLength(Participant.MaxNameLength);

        builder.HasIndex(p => new { p.RoomId, p.NormalizedName }).IsUnique();

        builder.Property(p => p.IsHost).IsRequired().HasDefaultValue(false);
        builder.Property(p => p.HasSubmitted).IsRequired().HasDefaultValue(false);

        builder.Property(p => p.EditKeyHash)
            .HasMaxLength(Participant.MaxEditKeyHashLength);

        builder.HasMany(p => p.AvailabilityBlocks)
            .WithOne(b => b.Participant)
            .HasForeignKey(b => b.ParticipantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
