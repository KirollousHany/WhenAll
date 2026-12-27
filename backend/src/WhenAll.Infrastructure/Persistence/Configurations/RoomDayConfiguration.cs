using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhenAll.Domain.Entities;

namespace WhenAll.Infrastructure.Persistence.Configurations;

public sealed class RoomDayConfiguration : IEntityTypeConfiguration<RoomDay>
{
    public void Configure(EntityTypeBuilder<RoomDay> builder)
    {
        builder.ToTable("RoomDays");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Date).IsRequired();

        builder.HasIndex(d => new { d.RoomId, d.Date }).IsUnique();
        builder.HasIndex(d => d.Date); // Speeds up lazy retention cleanup query
    }
}
