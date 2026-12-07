using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hirable.EF.migrations
{
    /// <inheritdoc />
    public partial class HardenMockInterviewConcurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MockInterviewMessages_SessionId_TurnNumber",
                table: "MockInterviewMessages");

            migrationBuilder.AlterColumn<string>(
                name: "Role",
                table: "MockInterviewMessages",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_MockInterviewMessages_SessionId_TurnNumber_Role",
                table: "MockInterviewMessages",
                columns: new[] { "SessionId", "TurnNumber", "Role" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MockInterviewMessages_SessionId_TurnNumber_Role",
                table: "MockInterviewMessages");

            migrationBuilder.AlterColumn<string>(
                name: "Role",
                table: "MockInterviewMessages",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.CreateIndex(
                name: "IX_MockInterviewMessages_SessionId_TurnNumber",
                table: "MockInterviewMessages",
                columns: new[] { "SessionId", "TurnNumber" });
        }
    }
}
