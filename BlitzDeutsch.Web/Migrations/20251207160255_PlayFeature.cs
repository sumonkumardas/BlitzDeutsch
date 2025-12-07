using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlitzDeutsch.Web.Migrations
{
    /// <inheritdoc />
    public partial class PlayFeature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PlaySessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    RightAnswerCount = table.Column<int>(type: "INTEGER", nullable: false),
                    WrongAnswerCount = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    MaxQuestions = table.Column<int>(type: "INTEGER", nullable: false),
                    Letter = table.Column<string>(type: "TEXT", maxLength: 1, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlaySessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlaySessions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WordInsights",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    WordEntryId = table.Column<int>(type: "INTEGER", nullable: false),
                    WrongGermanToEnglishCount = table.Column<int>(type: "INTEGER", nullable: false),
                    WrongEnglishToGermanCount = table.Column<int>(type: "INTEGER", nullable: false),
                    WrongPronunciationToGermanCount = table.Column<int>(type: "INTEGER", nullable: false),
                    WrongPronunciationToEnglishCount = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WordInsights", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WordInsights_WordEntries_WordEntryId",
                        column: x => x.WordEntryId,
                        principalTable: "WordEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlayQuestions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PlaySessionId = table.Column<int>(type: "INTEGER", nullable: false),
                    WordEntryId = table.Column<int>(type: "INTEGER", nullable: false),
                    QuestionType = table.Column<int>(type: "INTEGER", nullable: false),
                    QuestionNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    IsAnswered = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsCorrect = table.Column<bool>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlayQuestions_PlaySessions_PlaySessionId",
                        column: x => x.PlaySessionId,
                        principalTable: "PlaySessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PlayQuestions_WordEntries_WordEntryId",
                        column: x => x.WordEntryId,
                        principalTable: "WordEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PlayQuestions_PlaySessionId_QuestionNumber",
                table: "PlayQuestions",
                columns: new[] { "PlaySessionId", "QuestionNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_PlayQuestions_WordEntryId",
                table: "PlayQuestions",
                column: "WordEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_PlaySessions_UserId",
                table: "PlaySessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_WordInsights_WordEntryId",
                table: "WordInsights",
                column: "WordEntryId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlayQuestions");

            migrationBuilder.DropTable(
                name: "WordInsights");

            migrationBuilder.DropTable(
                name: "PlaySessions");
        }
    }
}
