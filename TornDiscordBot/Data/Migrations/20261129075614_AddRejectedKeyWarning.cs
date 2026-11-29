using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TornDiscordBot.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRejectedKeyWarning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "RejectedKeyWarningSent",
                table: "RegisteredUsers",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RejectedKeyWarningSent",
                table: "RegisteredUsers");
        }
    }
}
