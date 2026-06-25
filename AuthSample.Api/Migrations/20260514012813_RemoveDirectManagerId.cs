using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthSample.Api.Migrations
{
    /// <inheritdoc />
    public partial class RemoveDirectManagerId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReportingLines_Users_DirectManagerId",
                table: "ReportingLines");

            migrationBuilder.DropIndex(
                name: "IX_ReportingLines_DirectManagerId",
                table: "ReportingLines");

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DropColumn(
                name: "DirectManagerId",
                table: "ReportingLines");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EvaluationFormFieldValues");

            migrationBuilder.DeleteData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.AddColumn<int>(
                name: "DirectManagerId",
                table: "ReportingLines",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 5,
                column: "FieldType",
                value: "textarea");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 11,
                columns: new[] { "FieldType", "Label" },
                values: new object[] { "textarea", "9. Đánh giá kỹ năng/hiểu biết văn hóa" });

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 12,
                column: "Label",
                value: "- Văn hóa doanh nghiệp:");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 13,
                column: "Label",
                value: "- Kỹ năng mềm: Lãnh đạo, thuyết trình, lập kế hoạch…");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 14,
                column: "Label",
                value: "- Khác (nếu có):");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 15,
                column: "Label",
                value: "6. Đề xuất, kiến nghị khác (nếu có)");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 16,
                column: "AssignedRole",
                value: "DirectManager");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 17,
                column: "AssignedRole",
                value: "DirectManager");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 18,
                column: "AssignedRole",
                value: "DirectManager");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 19,
                column: "AssignedRole",
                value: "DirectManager");

            migrationBuilder.UpdateData(
                table: "FormSections",
                keyColumn: "Id",
                keyValue: 1,
                column: "EvaluatedBy",
                value: "DirectManager");

            migrationBuilder.UpdateData(
                table: "FormSections",
                keyColumn: "Id",
                keyValue: 2,
                column: "EvaluatedBy",
                value: "DirectManager");

            migrationBuilder.UpdateData(
                table: "FormSections",
                keyColumn: "Id",
                keyValue: 5,
                column: "EvaluatedBy",
                value: "DirectManager");

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "Description", "Name" },
                values: new object[] { 6, "Quản lý trực tiếp", "DirectManager" });

            migrationBuilder.UpdateData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 1,
                column: "AssignedRole",
                value: "DirectManager");

            migrationBuilder.CreateIndex(
                name: "IX_ReportingLines_DirectManagerId",
                table: "ReportingLines",
                column: "DirectManagerId");

            migrationBuilder.AddForeignKey(
                name: "FK_ReportingLines_Users_DirectManagerId",
                table: "ReportingLines",
                column: "DirectManagerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
