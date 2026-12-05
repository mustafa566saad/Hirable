using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hirable.EF.migrations
{
    /// <inheritdoc />
    public partial class HardenExamSessionsAndAnswerBounds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AssignedQuestionIdsJson",
                table: "ExamSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamSessions_DeveloperProfileId_ExamId_Active",
                table: "ExamSessions",
                columns: new[] { "DeveloperProfileId", "ExamId" },
                unique: true,
                filter: "[Status] IN ('Started', 'InProgress')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ExamSessions_DeveloperProfileId_ExamId_Active",
                table: "ExamSessions");

            migrationBuilder.DropColumn(
                name: "AssignedQuestionIdsJson",
                table: "ExamSessions");
        }
    }
}
