using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MentorDesk.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentTelegramIdIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Students_TelegramId",
                table: "Students",
                column: "TelegramId",
                unique: true,
                filter: "\"TelegramId\" IS NOT NULL AND \"Status\" = 'Active'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Students_TelegramId",
                table: "Students");
        }
    }
}
