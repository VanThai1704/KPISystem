using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AuthSample.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddMissingFormFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_HrAssignments_EmployeeId",
                table: "HrAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrAssignments_HrUserId",
                table: "HrAssignments");

            migrationBuilder.InsertData(
                table: "FormFields",
                columns: new[] { "Id", "AssignedRole", "DisplayOrder", "FieldType", "IsRequired", "Label", "ParentFieldId", "SectionId" },
                values: new object[,]
                {
                    { 11, "Employee", 11, "textarea", false, "9. Đánh giá kỹ năng/hiểu biết văn hóa", null, 4 },
                    { 15, "Employee", 15, "textarea", false, "6. Đề xuất, kiến nghị khác (nếu có)", null, 4 }
                });

            migrationBuilder.InsertData(
                table: "FormSections",
                columns: new[] { "Id", "DisplayOrder", "EvaluatedBy", "SectionName", "SectionType", "TemplateId", "Weight" },
                values: new object[] { 5, 5, "DirectManager", "5. Quản lý trực tiếp đánh giá", "freetext", 1, 0.00m });

            migrationBuilder.InsertData(
                table: "FormFields",
                columns: new[] { "Id", "AssignedRole", "DisplayOrder", "FieldType", "IsRequired", "Label", "ParentFieldId", "SectionId" },
                values: new object[,]
                {
                    { 12, "Employee", 12, "textarea", false, "- Văn hóa doanh nghiệp:", 11, 4 },
                    { 13, "Employee", 13, "textarea", false, "- Kỹ năng mềm: Lãnh đạo, thuyết trình, lập kế hoạch…", 11, 4 },
                    { 14, "Employee", 14, "textarea", false, "- Khác (nếu có):", 11, 4 },
                    { 16, "DirectManager", 1, "textarea", true, "1. Khả năng đảm nhận vị trí công việc", null, 5 },
                    { 17, "DirectManager", 2, "textarea", true, "2. Thái độ và trách nhiệm cá nhân đối với tổ chức", null, 5 },
                    { 18, "DirectManager", 3, "textarea", true, "3. Những mặt hạn chế cần khắc phục/điều chỉnh", null, 5 },
                    { 19, "DirectManager", 4, "textarea", false, "4. Ý kiến khác (nếu có) và Đề xuất", null, 5 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_HrAssignments_EffectiveTo",
                table: "HrAssignments",
                column: "EffectiveTo",
                filter: "[EffectiveTo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_HrAssignments_EmployeeId",
                table: "HrAssignments",
                column: "EmployeeId",
                filter: "[EmployeeId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_HrAssignments_EmployeeId_ScopeType_EffectiveTo",
                table: "HrAssignments",
                columns: new[] { "EmployeeId", "ScopeType", "EffectiveTo" });

            migrationBuilder.CreateIndex(
                name: "IX_HrAssignments_HrUserId",
                table: "HrAssignments",
                column: "HrUserId",
                filter: "[HrUserId] != 0");

            migrationBuilder.CreateIndex(
                name: "IX_HrAssignments_ScopeType",
                table: "HrAssignments",
                column: "ScopeType");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_HrAssignments_EffectiveTo",
                table: "HrAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrAssignments_EmployeeId",
                table: "HrAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrAssignments_EmployeeId_ScopeType_EffectiveTo",
                table: "HrAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrAssignments_HrUserId",
                table: "HrAssignments");

            migrationBuilder.DropIndex(
                name: "IX_HrAssignments_ScopeType",
                table: "HrAssignments");

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 17);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 18);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 19);

            migrationBuilder.DeleteData(
                table: "FormFields",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "FormSections",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.CreateIndex(
                name: "IX_HrAssignments_EmployeeId",
                table: "HrAssignments",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrAssignments_HrUserId",
                table: "HrAssignments",
                column: "HrUserId");
        }
    }
}
