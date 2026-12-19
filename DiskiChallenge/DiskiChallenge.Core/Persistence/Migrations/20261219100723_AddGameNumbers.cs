using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DiskiChallenge.Core.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGameNumbers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Rounds_RoomId_Number",
                table: "Rounds");

            migrationBuilder.AddColumn<int>(
                name: "GameNumber",
                table: "Rounds",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "IX_Rounds_RoomId_GameNumber_Number",
                table: "Rounds",
                columns: new[] { "RoomId", "GameNumber", "Number" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Rounds_RoomId_GameNumber_Number",
                table: "Rounds");

            migrationBuilder.DropColumn(
                name: "GameNumber",
                table: "Rounds");

            migrationBuilder.CreateIndex(
                name: "IX_Rounds_RoomId_Number",
                table: "Rounds",
                columns: new[] { "RoomId", "Number" },
                unique: true);
        }
    }
}
