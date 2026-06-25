using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthSample.Api.Migrations
{
    /// <inheritdoc />
    public partial class FixModelChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MiddleManagerId",
                table: "ReportingLines",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReportingLines_MiddleManagerId",
                table: "ReportingLines",
                column: "MiddleManagerId");

            migrationBuilder.AddForeignKey(
                name: "FK_ReportingLines_Users_MiddleManagerId",
                table: "ReportingLines",
                column: "MiddleManagerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReportingLines_Users_MiddleManagerId",
                table: "ReportingLines");

            migrationBuilder.DropIndex(
                name: "IX_ReportingLines_MiddleManagerId",
                table: "ReportingLines");

            migrationBuilder.DropColumn(
                name: "MiddleManagerId",
                table: "ReportingLines");
        }
    }
}
