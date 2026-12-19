using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DiskiChallenge.Core.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRoundDuration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RoundDurationSeconds",
                table: "Rooms",
                type: "integer",
                nullable: false,
                defaultValue: 35);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RoundDurationSeconds",
                table: "Rooms");
        }
    }
}
