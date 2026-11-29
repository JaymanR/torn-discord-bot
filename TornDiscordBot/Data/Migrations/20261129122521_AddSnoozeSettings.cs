using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TornDiscordBot.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSnoozeSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The defaults give users who registered earlier the same settings as new ones.
            migrationBuilder.AddColumn<int>(
                name: "SnoozeIntervalMinutes",
                table: "RegisteredUsers",
                type: "INTEGER",
                nullable: false,
                defaultValue: 15);

            migrationBuilder.AddColumn<int>(
                name: "SnoozeRepeats",
                table: "RegisteredUsers",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            // Reminders that have had two or more messages have nothing left to send under the default.
            // 2147483647 is the sent count that records this.
            migrationBuilder.Sql("UPDATE Reminders SET SentCount = 2147483647 WHERE SentCount >= 2;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SnoozeIntervalMinutes",
                table: "RegisteredUsers");

            migrationBuilder.DropColumn(
                name: "SnoozeRepeats",
                table: "RegisteredUsers");
        }
    }
}
