using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhenAll.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227142556_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                DisplayName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Rooms",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                OwnerId = table.Column<int>(type: "int", nullable: false),
                PublicToken = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                TimeZoneId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                DailyStartHour = table.Column<int>(type: "int", nullable: false),
                DailyEndHour = table.Column<int>(type: "int", nullable: false),
                IsRevealed = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Rooms", x => x.Id);
                table.CheckConstraint("CK_Rooms_DailyWindow", "[DailyStartHour] >= 0 AND [DailyEndHour] <= 24 AND [DailyEndHour] > [DailyStartHour]");
                table.ForeignKey(
                    name: "FK_Rooms_Users_OwnerId",
                    column: x => x.OwnerId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Participants",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                RoomId = table.Column<int>(type: "int", nullable: false),
                DisplayName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                NormalizedName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                IsHost = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                HasSubmitted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                EditKeyHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Participants", x => x.Id);
                table.ForeignKey(
                    name: "FK_Participants_Rooms_RoomId",
                    column: x => x.RoomId,
                    principalTable: "Rooms",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "RoomDays",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                RoomId = table.Column<int>(type: "int", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RoomDays", x => x.Id);
                table.ForeignKey(
                    name: "FK_RoomDays_Rooms_RoomId",
                    column: x => x.RoomId,
                    principalTable: "Rooms",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AvailabilityBlocks",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ParticipantId = table.Column<int>(type: "int", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                StartHour = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AvailabilityBlocks", x => x.Id);
                table.ForeignKey(
                    name: "FK_AvailabilityBlocks_Participants_ParticipantId",
                    column: x => x.ParticipantId,
                    principalTable: "Participants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AvailabilityBlocks_ParticipantId_Date_StartHour",
            table: "AvailabilityBlocks",
            columns: new[] { "ParticipantId", "Date", "StartHour" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Participants_RoomId_NormalizedName",
            table: "Participants",
            columns: new[] { "RoomId", "NormalizedName" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RoomDays_Date",
            table: "RoomDays",
            column: "Date");

        migrationBuilder.CreateIndex(
            name: "IX_RoomDays_RoomId_Date",
            table: "RoomDays",
            columns: new[] { "RoomId", "Date" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Rooms_OwnerId",
            table: "Rooms",
            column: "OwnerId");

        migrationBuilder.CreateIndex(
            name: "IX_Rooms_PublicToken",
            table: "Rooms",
            column: "PublicToken",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            table: "Users",
            column: "Email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AvailabilityBlocks");

        migrationBuilder.DropTable(
            name: "RoomDays");

        migrationBuilder.DropTable(
            name: "Participants");

        migrationBuilder.DropTable(
            name: "Rooms");

        migrationBuilder.DropTable(
            name: "Users");
    }
}
