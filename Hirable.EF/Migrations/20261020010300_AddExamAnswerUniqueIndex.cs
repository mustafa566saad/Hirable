using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hirable.EF.migrations
{
    /// <inheritdoc />
    public partial class AddExamAnswerUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ExamAnswers_ExamSessionId",
                table: "ExamAnswers");

            migrationBuilder.CreateIndex(
                name: "IX_ExamAnswers_ExamSessionId_QuestionId",
                table: "ExamAnswers",
                columns: new[] { "ExamSessionId", "QuestionId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ExamAnswers_ExamSessionId_QuestionId",
                table: "ExamAnswers");

            migrationBuilder.CreateIndex(
                name: "IX_ExamAnswers_ExamSessionId",
                table: "ExamAnswers",
                column: "ExamSessionId");
        }
    }
}
