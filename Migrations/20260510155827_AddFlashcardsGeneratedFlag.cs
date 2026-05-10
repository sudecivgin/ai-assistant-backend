using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ai_assistant_api.Migrations
{
    /// <inheritdoc />
    public partial class AddFlashcardsGeneratedFlag : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "FlashcardsGenerated",
                table: "PdfSummaries",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FlashcardsGenerated",
                table: "PdfSummaries");
        }
    }
}
