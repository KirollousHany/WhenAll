using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhenAll.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227180446_AddRoomJoinMode : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "JoinMode",
            table: "Rooms",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "MaxParticipantsCount",
            table: "Rooms",
            type: "int",
            nullable: false,
            defaultValue: 0);

        // Backfill existing Roster rooms with their current participant count.
        migrationBuilder.Sql("""
            UPDATE r
            SET r.[MaxParticipantsCount] = (
                SELECT COUNT(*) FROM [Participants] p WHERE p.[RoomId] = r.[Id]
            )
            FROM [Rooms] r
            WHERE r.[MaxParticipantsCount] = 0;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "JoinMode",
            table: "Rooms");

        migrationBuilder.DropColumn(
            name: "MaxParticipantsCount",
            table: "Rooms");
    }
}
