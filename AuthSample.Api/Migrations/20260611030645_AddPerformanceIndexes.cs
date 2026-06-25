using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthSample.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ReportingLines_EmployeeId",
                table: "ReportingLines");

            migrationBuilder.DropIndex(
                name: "IX_Evaluations_EvaluateeId",
                table: "Evaluations");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_EvaluationId",
                table: "AuditLogs");

            migrationBuilder.CreateIndex(
                name: "IX_ReportingLines_EmployeeId_EffectiveFrom_EffectiveTo",
                table: "ReportingLines",
                columns: new[] { "EmployeeId", "EffectiveFrom", "EffectiveTo" });

            migrationBuilder.CreateIndex(
                name: "IX_Evaluations_CreatedAt",
                table: "Evaluations",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Evaluations_EvaluateeId_PeriodId_TemplateId",
                table: "Evaluations",
                columns: new[] { "EvaluateeId", "PeriodId", "TemplateId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Evaluations_Status",
                table: "Evaluations",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_EvaluationId_CreatedAt",
                table: "AuditLogs",
                columns: new[] { "EvaluationId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ReportingLines_EmployeeId_EffectiveFrom_EffectiveTo",
                table: "ReportingLines");

            migrationBuilder.DropIndex(
                name: "IX_Evaluations_CreatedAt",
                table: "Evaluations");

            migrationBuilder.DropIndex(
                name: "IX_Evaluations_EvaluateeId_PeriodId_TemplateId",
                table: "Evaluations");

            migrationBuilder.DropIndex(
                name: "IX_Evaluations_Status",
                table: "Evaluations");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_EvaluationId_CreatedAt",
                table: "AuditLogs");

            migrationBuilder.CreateIndex(
                name: "IX_ReportingLines_EmployeeId",
                table: "ReportingLines",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_Evaluations_EvaluateeId",
                table: "Evaluations",
                column: "EvaluateeId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_EvaluationId",
                table: "AuditLogs",
                column: "EvaluationId");
        }
    }
}
