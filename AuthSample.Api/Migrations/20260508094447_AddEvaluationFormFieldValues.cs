using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthSample.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddEvaluationFormFieldValues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EvaluationFormFieldValues",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EvaluationId = table.Column<int>(type: "int", nullable: false),
                    FormFieldId = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvaluationFormFieldValues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvaluationFormFieldValues_Evaluations_EvaluationId",
                        column: x => x.EvaluationId,
                        principalTable: "Evaluations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EvaluationFormFieldValues_FormFields_FormFieldId",
                        column: x => x.FormFieldId,
                        principalTable: "FormFields",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EvaluationFormFieldValues_EvaluationId_FormFieldId",
                table: "EvaluationFormFieldValues",
                columns: new[] { "EvaluationId", "FormFieldId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EvaluationFormFieldValues_FormFieldId",
                table: "EvaluationFormFieldValues",
                column: "FormFieldId");

            migrationBuilder.DeleteData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.UpdateData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "AssignedRole", "CanReject", "StepDescription", "StepName", "Weight", "WeightNote" },
                values: new object[] { "DirectManager", true, "Quản lý trực tiếp chấm điểm và nhận xét", "QLTT chấm điểm", 60.00m, "60% trọng số chính từ quản lý trực tiếp" });

            migrationBuilder.UpdateData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "AssignedRole", "CanReject", "DueDays", "StepDescription", "StepName", "Weight", "WeightNote" },
                values: new object[] { "HR", false, 5, "HR đánh giá soft skills, văn hóa doanh nghiệp và tính tuân thủ", "HR đánh giá", 15.00m, "15% từ góc nhìn HR (soft skills, văn hóa doanh nghiệp)" });

            migrationBuilder.UpdateData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "AssignedRole", "CanReject", "StepDescription", "StepName", "Weight", "WeightNote" },
                values: new object[] { "SeniorManager", true, "Quản lý cấp cao phê duyệt cuối cùng và điều chỉnh điểm nếu cần", "QLCC phê duyệt & điều chỉnh", 25.00m, "25% quyết định chốt điểm cuối từ cấp cao" });

            migrationBuilder.UpdateData(
                table: "WorkflowTemplates",
                keyColumn: "Id",
                keyValue: 1,
                column: "Description",
                value: "Quy trình đánh giá KPI nhân viên: QLTT chấm điểm → HR đánh giá → QLCC phê duyệt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EvaluationFormFieldValues");

            migrationBuilder.UpdateData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "AssignedRole", "CanReject", "StepDescription", "StepName", "Weight", "WeightNote" },
                values: new object[] { "Employee", false, "Nhân viên tự chấm điểm và kê khai công việc", "Nhân viên tự đánh giá", 20.00m, "20% để NV tự nhận thức" });

            migrationBuilder.UpdateData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "AssignedRole", "CanReject", "DueDays", "StepDescription", "StepName", "Weight", "WeightNote" },
                values: new object[] { "DirectManager", true, 7, "Quản lý trực tiếp chấm điểm và nhận xét", "QLTT chấm điểm", 50.00m, "50% trọng số chính từ quản lý trực tiếp" });

            migrationBuilder.UpdateData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "AssignedRole", "CanReject", "StepDescription", "StepName", "Weight", "WeightNote" },
                values: new object[] { "HR", false, "HR đánh giá soft skills, văn hóa doanh nghiệp", "HR đánh giá năng lực", 10.00m, "10% từ góc nhìn HR (soft skills, văn hóa doanh nghiệp)" });

            migrationBuilder.InsertData(
                table: "WorkflowSteps",
                columns: new[] { "Id", "AssignedRole", "CanReject", "DueDays", "IsRequired", "StepDescription", "StepName", "StepOrder", "Weight", "WeightNote", "WorkflowId" },
                values: new object[] { 4, "SeniorManager", true, 5, true, "Quản lý cấp cao phê duyệt cuối cùng và điều chỉnh điểm nếu cần", "QLCC phê duyệt & điều chỉnh", 4, 20.00m, "20% quyết định chốt điểm cuối từ cấp cao", 1 });

            migrationBuilder.UpdateData(
                table: "WorkflowTemplates",
                keyColumn: "Id",
                keyValue: 1,
                column: "Description",
                value: "Quy trình đánh giá KPI nhân viên: NV tự đánh giá → QLTT chấm điểm → HR đánh giá → QLCC phê duyệt");
        }
    }
}
