using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AuthSample.Api.Migrations
{
    /// <inheritdoc />
    public partial class MakeAssigneeNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "AssigneeId",
                table: "EvaluationSteps",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.InsertData(
                table: "EvaluationPeriods",
                columns: new[] { "Id", "EndDate", "IsActive", "Name", "PeriodType", "StartDate" },
                values: new object[] { 1, new DateOnly(2026, 6, 30), true, "Kỳ 6 tháng đầu 2026", "biannual", new DateOnly(2026, 1, 1) });

            migrationBuilder.InsertData(
                table: "EvaluationPeriods",
                columns: new[] { "Id", "EndDate", "Name", "PeriodType", "StartDate" },
                values: new object[] { 2, new DateOnly(2026, 12, 31), "Kỳ 6 tháng cuối 2026", "biannual", new DateOnly(2026, 7, 1) });

            migrationBuilder.InsertData(
                table: "WorkflowTemplates",
                columns: new[] { "Id", "CreatedAt", "Description", "IsActive", "Name", "TargetRole", "TotalWeight", "UpdatedAt" },
                values: new object[] { 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Quy trình đánh giá KPI nhân viên: NV tự đánh giá → QLTT chấm điểm → HR đánh giá → QLCC phê duyệt", true, "Quy trình đánh giá Nhân viên", "employee", 100.00m, null });

            migrationBuilder.InsertData(
                table: "FormTemplates",
                columns: new[] { "Id", "CreatedAt", "IsActive", "Name", "RequiresDirectMgr", "RequiresHr", "RequiresSeniorMgr", "TargetRole", "WorkflowId" },
                values: new object[] { 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "Phiếu đánh giá KPI Nhân viên", true, true, true, "employee", 1 });

            migrationBuilder.InsertData(
                table: "WorkflowSteps",
                columns: new[] { "Id", "AssignedRole", "CanReject", "DueDays", "IsRequired", "StepDescription", "StepName", "StepOrder", "Weight", "WeightNote", "WorkflowId" },
                values: new object[,]
                {
                    { 1, "employee", false, 7, true, "Nhân viên tự chấm điểm và kê khai công việc", "Nhân viên tự đánh giá", 1, 20.00m, "20% để NV tự nhận thức", 1 },
                    { 2, "direct_manager", true, 7, true, "Quản lý trực tiếp chấm điểm và nhận xét", "QLTT chấm điểm", 2, 50.00m, "50% trọng số chính từ quản lý trực tiếp", 1 }
                });

            migrationBuilder.InsertData(
                table: "WorkflowSteps",
                columns: new[] { "Id", "AssignedRole", "CanReject", "DueDays", "StepDescription", "StepName", "StepOrder", "Weight", "WeightNote", "WorkflowId" },
                values: new object[] { 3, "hr", false, 5, "HR đánh giá soft skills, văn hóa doanh nghiệp", "HR đánh giá năng lực", 3, 10.00m, "10% từ góc nhìn HR (soft skills, văn hóa doanh nghiệp)", 1 });

            migrationBuilder.InsertData(
                table: "WorkflowSteps",
                columns: new[] { "Id", "AssignedRole", "CanReject", "DueDays", "IsRequired", "StepDescription", "StepName", "StepOrder", "Weight", "WeightNote", "WorkflowId" },
                values: new object[] { 4, "senior_manager", true, 5, true, "Quản lý cấp cao phê duyệt cuối cùng và điều chỉnh điểm nếu cần", "QLCC phê duyệt & điều chỉnh", 4, 20.00m, "20% quyết định chốt điểm cuối từ cấp cao", 1 });

            migrationBuilder.InsertData(
                table: "FormSections",
                columns: new[] { "Id", "DisplayOrder", "EvaluatedBy", "SectionName", "SectionType", "TemplateId", "Weight" },
                values: new object[,]
                {
                    { 1, 1, "direct_manager", "1. Hiệu quả công việc", "criteria", 1, 60.00m },
                    { 2, 2, "direct_manager", "2. Kỹ năng, kiến thức", "criteria", 1, 25.00m },
                    { 3, 3, "hr", "3. Tính tuân thủ và tham gia phong trào", "criteria", 1, 15.00m },
                    { 4, 4, "employee", "4. Nhân sự kê khai", "freetext", 1, 0.00m }
                });

            migrationBuilder.InsertData(
                table: "Criteria",
                columns: new[] { "Id", "Description", "DisplayOrder", "MaxScore", "Name", "SectionId", "Weight" },
                values: new object[,]
                {
                    { 1, null, 1, 100m, "Hoàn thành công việc trong các tháng", 1, 30.00m },
                    { 2, null, 2, 100m, "Chất lượng, hiệu quả công việc, Kiểm soát công việc", 1, 30.00m },
                    { 3, null, 3, 100m, "Thái độ và trách nhiệm", 1, 20.00m },
                    { 4, null, 4, 100m, "Sáng tạo trong công việc", 1, 20.00m },
                    { 5, null, 1, 100m, "Kỹ năng làm việc nhóm", 2, 30.00m },
                    { 6, null, 2, 100m, "Mức độ tương tác, phối hợp", 2, 30.00m },
                    { 7, null, 3, 100m, "Kiến thức", 2, 20.00m },
                    { 8, null, 4, 100m, "Kiểm soát công việc", 2, 20.00m },
                    { 9, null, 1, 100m, "Tuân thủ nội quy Công ty", 3, 70.00m },
                    { 10, null, 2, 100m, "Mức độ tham gia các phong trào/tập thể", 3, 30.00m }
                });

            migrationBuilder.InsertData(
                table: "FormFields",
                columns: new[] { "Id", "AssignedRole", "DisplayOrder", "FieldType", "IsRequired", "Label", "ParentFieldId", "SectionId" },
                values: new object[,]
                {
                    { 1, "employee", 1, "textarea", true, "1. Những công việc đã đạt được (Nêu cụ thể các công việc)", null, 4 },
                    { 2, "employee", 2, "textarea", true, "2. Những công việc chưa hoàn thành, nguyên nhân và cá nhân đề xuất giải pháp", null, 4 },
                    { 3, "employee", 3, "textarea", true, "3. Kế hoạch triển khai công việc được giao trong thời gian tới", null, 4 },
                    { 4, "employee", 4, "textarea", false, "4. Các sáng kiến/thành tích vượt trội (nếu có)", null, 4 },
                    { 5, "employee", 5, "textarea", false, "5. Các sai phạm/vi phạm trong quá trình thực hiện công việc (nếu có)", null, 4 },
                    { 6, "employee", 6, "textarea", false, "5.1 Các sai phạm/vi phạm", 5, 4 },
                    { 7, "employee", 7, "textarea", false, "5.2 Nguyên nhân", 5, 4 },
                    { 8, "employee", 8, "textarea", false, "5.3 Hậu quả/Thiệt hại (nếu có)", 5, 4 },
                    { 9, "employee", 9, "textarea", false, "5.4 Giải pháp khắc phục", 5, 4 },
                    { 10, "employee", 10, "textarea", false, "5.5 Đề xuất hình thức kỷ luật", 5, 4 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Criteria",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Criteria",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Criteria",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Criteria",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Criteria",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Criteria",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Criteria",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Criteria",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Criteria",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Criteria",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "EvaluationPeriods",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "EvaluationPeriods",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "WorkflowSteps",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "FormSections",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "FormSections",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "FormSections",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "FormSections",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "FormTemplates",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "WorkflowTemplates",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.AlterColumn<int>(
                name: "AssigneeId",
                table: "EvaluationSteps",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
