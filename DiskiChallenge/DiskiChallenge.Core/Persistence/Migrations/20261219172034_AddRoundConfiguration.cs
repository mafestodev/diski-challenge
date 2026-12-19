using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DiskiChallenge.Core.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRoundConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TotalRounds",
                table: "Rounds",
                type: "integer",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<int>(
                name: "RoundCount",
                table: "Rooms",
                type: "integer",
                nullable: false,
                defaultValue: 5);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TotalRounds",
                table: "Rounds");

            migrationBuilder.DropColumn(
                name: "RoundCount",
                table: "Rooms");
        }
    }
}
