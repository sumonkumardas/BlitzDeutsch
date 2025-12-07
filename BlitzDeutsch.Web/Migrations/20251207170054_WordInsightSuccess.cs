using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlitzDeutsch.Web.Migrations
{
    /// <inheritdoc />
    public partial class WordInsightSuccess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RightEnglishToGermanCount",
                table: "WordInsights",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "RightGermanToEnglishCount",
                table: "WordInsights",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "RightPronunciationToEnglishCount",
                table: "WordInsights",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "RightPronunciationToGermanCount",
                table: "WordInsights",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RightEnglishToGermanCount",
                table: "WordInsights");

            migrationBuilder.DropColumn(
                name: "RightGermanToEnglishCount",
                table: "WordInsights");

            migrationBuilder.DropColumn(
                name: "RightPronunciationToEnglishCount",
                table: "WordInsights");

            migrationBuilder.DropColumn(
                name: "RightPronunciationToGermanCount",
                table: "WordInsights");
        }
    }
}
