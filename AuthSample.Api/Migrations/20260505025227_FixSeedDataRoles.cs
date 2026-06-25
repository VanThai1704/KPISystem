using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthSample.Api.Migrations
{
    /// <inheritdoc />
    public partial class FixSeedDataRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 1,
                column: "AssignedRole",
                value: "Employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 2,
                column: "AssignedRole",
                value: "Employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 3,
                column: "AssignedRole",
                value: "Employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 4,
                column: "AssignedRole",
                value: "Employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 5,
                column: "AssignedRole",
                value: "Employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 6,
                column: "AssignedRole",
                value: "Employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 7,
                column: "AssignedRole",
                value: "Employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 8,
                column: "AssignedRole",
                value: "Employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 9,
                column: "AssignedRole",
                value: "Employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 10,
                column: "AssignedRole",
                value: "Employee");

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
                keyValue: 3,
                column: "EvaluatedBy",
                value: "HR");

            migrationBuilder.UpdateData(
                table: "FormSections",
                keyColumn: "Id",
                keyValue: 4,
                column: "EvaluatedBy",
                value: "Employee");

            migrationBuilder.UpdateData(
                table: "FormTemplates",
                keyColumn: "Id",
                keyValue: 1,
                column: "TargetRole",
                value: "Employee");

            migrationBuilder.UpdateData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 1,
                column: "AssignedRole",
                value: "Employee");

            migrationBuilder.UpdateData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 2,
                column: "AssignedRole",
                value: "DirectManager");

            migrationBuilder.UpdateData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 3,
                column: "AssignedRole",
                value: "HR");

            migrationBuilder.UpdateData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 4,
                column: "AssignedRole",
                value: "SeniorManager");

            migrationBuilder.UpdateData(
                table: "WorkflowTemplates",
                keyColumn: "Id",
                keyValue: 1,
                column: "TargetRole",
                value: "Employee");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 1,
                column: "AssignedRole",
                value: "employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 2,
                column: "AssignedRole",
                value: "employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 3,
                column: "AssignedRole",
                value: "employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 4,
                column: "AssignedRole",
                value: "employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 5,
                column: "AssignedRole",
                value: "employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 6,
                column: "AssignedRole",
                value: "employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 7,
                column: "AssignedRole",
                value: "employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 8,
                column: "AssignedRole",
                value: "employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 9,
                column: "AssignedRole",
                value: "employee");

            migrationBuilder.UpdateData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 10,
                column: "AssignedRole",
                value: "employee");

            migrationBuilder.UpdateData(
                table: "FormSections",
                keyColumn: "Id",
                keyValue: 1,
                column: "EvaluatedBy",
                value: "direct_manager");

            migrationBuilder.UpdateData(
                table: "FormSections",
                keyColumn: "Id",
                keyValue: 2,
                column: "EvaluatedBy",
                value: "direct_manager");

            migrationBuilder.UpdateData(
                table: "FormSections",
                keyColumn: "Id",
                keyValue: 3,
                column: "EvaluatedBy",
                value: "hr");

            migrationBuilder.UpdateData(
                table: "FormSections",
                keyColumn: "Id",
                keyValue: 4,
                column: "EvaluatedBy",
                value: "employee");

            migrationBuilder.UpdateData(
                table: "FormTemplates",
                keyColumn: "Id",
                keyValue: 1,
                column: "TargetRole",
                value: "employee");

            migrationBuilder.UpdateData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 1,
                column: "AssignedRole",
                value: "employee");

            migrationBuilder.UpdateData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 2,
                column: "AssignedRole",
                value: "direct_manager");

            migrationBuilder.UpdateData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 3,
                column: "AssignedRole",
                value: "hr");

            migrationBuilder.UpdateData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 4,
                column: "AssignedRole",
                value: "senior_manager");

            migrationBuilder.UpdateData(
                table: "WorkflowTemplates",
                keyColumn: "Id",
                keyValue: 1,
                column: "TargetRole",
                value: "employee");
        }
    }
}
