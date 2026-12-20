using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DiskiChallenge.Core.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDefaultRoundDuration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "RoundDurationSeconds",
                table: "Rooms",
                type: "integer",
                nullable: false,
                defaultValue: 120,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 35);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "RoundDurationSeconds",
                table: "Rooms",
                type: "integer",
                nullable: false,
                defaultValue: 35,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 120);
        }
    }
}
