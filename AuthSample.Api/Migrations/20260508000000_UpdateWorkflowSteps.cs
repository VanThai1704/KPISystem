using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthSample.Api.Migrations;

public partial class UpdateWorkflowSteps : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Delete existing workflow steps (will be recreated with new values)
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

        // Insert new workflow steps (3 steps, total = 100%)
        // Flow: DirectManager (QLTT) → HR → SeniorManager (QLCC)
        migrationBuilder.InsertData(
            table: "WorkflowSteps",
            columns: new[] { "Id", "WorkflowId", "StepOrder", "StepName", "StepDescription", "AssignedRole", "Weight", "WeightNote", "IsRequired", "CanReject", "DueDays" },
            values: new object[,]
            {
                { 1, 1, 1, "QLTT chấm điểm", "Quản lý trực tiếp chấm điểm và nhận xét", "DirectManager", 60.00m, "60% trọng số chính từ quản lý trực tiếp", true, true, 7 },
                { 2, 1, 2, "HR đánh giá", "HR đánh giá soft skills, văn hóa doanh nghiệp và tính tuân thủ", "HR", 15.00m, "15% từ góc nhìn HR (soft skills, văn hóa doanh nghiệp)", true, false, 5 },
                { 3, 1, 3, "QLCC phê duyệt & điều chỉnh", "Quản lý cấp cao phê duyệt cuối cùng và điều chỉnh điểm nếu cần", "SeniorManager", 25.00m, "25% quyết định chốt điểm cuối từ cấp cao", true, true, 5 }
            });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Delete new workflow steps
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

        // Restore old workflow steps (4 steps)
        migrationBuilder.InsertData(
            table: "WorkflowSteps",
            columns: new[] { "Id", "WorkflowId", "StepOrder", "StepName", "StepDescription", "AssignedRole", "Weight", "WeightNote", "IsRequired", "CanReject", "DueDays" },
            values: new object[,]
            {
                { 1, 1, 1, "Nhân viên tự đánh giá", "Nhân viên tự chấm điểm và kê khai công việc", "Employee", 20.00m, "20% để NV tự nhận thức", true, false, 7 },
                { 2, 1, 2, "QLTT chấm điểm", "Quản lý trực tiếp chấm điểm và nhận xét", "DirectManager", 50.00m, "50% trọng số chính từ quản lý trực tiếp", true, true, 7 },
                { 3, 1, 3, "HR đánh giá năng lực", "HR đánh giá soft skills, văn hóa doanh nghiệp", "HR", 10.00m, "10% từ góc nhìn HR (soft skills, văn hóa doanh nghiệp)", false, false, 5 },
                { 4, 1, 4, "QLCC phê duyệt & điều chỉnh", "Quản lý cấp cao phê duyệt cuối cùng và điều chỉnh điểm nếu cần", "SeniorManager", 20.00m, "20% quyết định chốt điểm cuối từ cấp cao", true, true, 5 }
            });
    }
}
