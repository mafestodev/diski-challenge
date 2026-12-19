using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DiskiChallenge.Core.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSinglePlayerMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSinglePlayer",
                table: "Rooms",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsSinglePlayer",
                table: "Rooms");
        }
    }
}
