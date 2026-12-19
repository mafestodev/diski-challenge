using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DiskiChallenge.Core.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionBankVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "QuestionBankId",
                table: "Rounds",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "sample-v1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "QuestionBankId",
                table: "Rounds");
        }
    }
}
