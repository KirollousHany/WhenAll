using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhenAll.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227174200_SwitchToHalfHourBlocks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "StartHour",
            table: "AvailabilityBlocks",
            newName: "StartMinute");

        migrationBuilder.RenameIndex(
            name: "IX_AvailabilityBlocks_ParticipantId_Date_StartHour",
            table: "AvailabilityBlocks",
            newName: "IX_AvailabilityBlocks_ParticipantId_Date_StartMinute");

        // Convert existing whole-hour rows (e.g. 17 -> 1020 & 1050) so existing rooms preserve exact availability.
        migrationBuilder.Sql("""
            UPDATE [AvailabilityBlocks]
            SET [StartMinute] = [StartMinute] * 60
            WHERE [StartMinute] BETWEEN 0 AND 23;

            INSERT INTO [AvailabilityBlocks] ([ParticipantId], [Date], [StartMinute])
            SELECT b.[ParticipantId], b.[Date], b.[StartMinute] + 30
            FROM [AvailabilityBlocks] b
            WHERE b.[StartMinute] % 60 = 0
              AND b.[StartMinute] <= 1380
              AND NOT EXISTS (
                  SELECT 1 FROM [AvailabilityBlocks] x
                  WHERE x.[ParticipantId] = b.[ParticipantId]
                    AND x.[Date] = b.[Date]
                    AND x.[StartMinute] = b.[StartMinute] + 30
              );
            """);

        migrationBuilder.AddCheckConstraint(
            name: "CK_AvailabilityBlocks_StartMinute",
            table: "AvailabilityBlocks",
            sql: "[StartMinute] >= 0 AND [StartMinute] <= 1410 AND [StartMinute] % 30 = 0");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_AvailabilityBlocks_StartMinute",
            table: "AvailabilityBlocks");

        migrationBuilder.RenameColumn(
            name: "StartMinute",
            table: "AvailabilityBlocks",
            newName: "StartHour");

        migrationBuilder.RenameIndex(
            name: "IX_AvailabilityBlocks_ParticipantId_Date_StartMinute",
            table: "AvailabilityBlocks",
            newName: "IX_AvailabilityBlocks_ParticipantId_Date_StartHour");
    }
}
