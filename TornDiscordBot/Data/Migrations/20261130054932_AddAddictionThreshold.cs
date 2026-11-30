using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TornDiscordBot.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAddictionThreshold : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AddictionThreshold",
                table: "RegisteredUsers",
                type: "INTEGER",
                nullable: false,
                defaultValue: 10);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AddictionThreshold",
                table: "RegisteredUsers");
        }
    }
}
