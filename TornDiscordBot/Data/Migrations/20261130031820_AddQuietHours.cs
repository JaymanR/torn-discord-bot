using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TornDiscordBot.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddQuietHours : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                table: "RegisteredUsers",
                type: "TEXT",
                nullable: false,
                defaultValue: "Etc/UTC");

            migrationBuilder.CreateTable(
                name: "QuietPeriods",
                columns: table => new
                {
                    DiscordUserId = table.Column<long>(type: "INTEGER", nullable: false),
                    Day = table.Column<int>(type: "INTEGER", nullable: false),
                    From = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    Until = table.Column<TimeOnly>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuietPeriods", x => new { x.DiscordUserId, x.Day });
                    table.ForeignKey(
                        name: "FK_QuietPeriods_RegisteredUsers_DiscordUserId",
                        column: x => x.DiscordUserId,
                        principalTable: "RegisteredUsers",
                        principalColumn: "DiscordUserId",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuietPeriods");

            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                table: "RegisteredUsers");
        }
    }
}
