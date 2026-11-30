using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TornDiscordBot.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDailyReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DailyReports",
                columns: table => new
                {
                    DiscordUserId = table.Column<long>(type: "INTEGER", nullable: false),
                    PreviousSnapshot = table.Column<string>(type: "TEXT", nullable: true),
                    LatestSnapshot = table.Column<string>(type: "TEXT", nullable: true),
                    IsReportPending = table.Column<bool>(type: "INTEGER", nullable: false),
                    NextCheckAt = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyReports", x => x.DiscordUserId);
                    table.ForeignKey(
                        name: "FK_DailyReports_RegisteredUsers_DiscordUserId",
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
                name: "DailyReports");
        }
    }
}
