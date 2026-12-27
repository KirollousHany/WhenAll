using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhenAll.Domain.Entities;

namespace WhenAll.Infrastructure.Persistence.Configurations;

public sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Rooms", t =>
        {
            t.HasCheckConstraint(
                "CK_Rooms_DailyWindow",
                "[DailyStartHour] >= 0 AND [DailyEndHour] <= 24 AND [DailyEndHour] > [DailyStartHour]");
        });

        builder.HasKey(r => r.Id);

        builder.Property(r => r.PublicToken)
            .IsRequired()
            .HasMaxLength(64);

        builder.HasIndex(r => r.PublicToken).IsUnique();
        builder.HasIndex(r => r.OwnerId);

        builder.Property(r => r.Title)
            .IsRequired()
            .HasMaxLength(Room.MaxTitleLength);

        builder.Property(r => r.TimeZoneId)
            .IsRequired()
            .HasMaxLength(Room.MaxTimeZoneIdLength);

        builder.Property(r => r.DailyStartHour).IsRequired();
        builder.Property(r => r.DailyEndHour).IsRequired();
        builder.Property(r => r.JoinMode).IsRequired().HasDefaultValue(WhenAll.Domain.Enums.RoomJoinMode.Roster);
        builder.Property(r => r.MaxParticipantsCount).IsRequired().HasDefaultValue(0);
        builder.Property(r => r.IsRevealed).IsRequired().HasDefaultValue(false);
        builder.Property(r => r.CreatedAtUtc).IsRequired();

        builder.Ignore(r => r.TimeWindow);
        builder.Ignore(r => r.ExpectedParticipants);
        builder.Ignore(r => r.SubmittedCount);
        builder.Ignore(r => r.CanViewResults);

        builder.HasMany(r => r.Days)
            .WithOne(d => d.Room)
            .HasForeignKey(d => d.RoomId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(r => r.Participants)
            .WithOne(p => p.Room)
            .HasForeignKey(p => p.RoomId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
