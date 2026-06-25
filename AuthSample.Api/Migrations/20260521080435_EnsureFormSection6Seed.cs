using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthSample.Api.Migrations
{
    /// <inheritdoc />
    public partial class EnsureFormSection6Seed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM [FormSections] WHERE [Id] = 6)
                INSERT INTO [FormSections] ([Id], [DisplayOrder], [EvaluatedBy], [SectionName], [SectionType], [TemplateId], [Weight])
                VALUES (6, 6, N'SeniorManager', N'6. Quản lý cấp cao đánh giá', N'freetext', 1, 0.00);
                """);

            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM [FormFields] WHERE [Id] = 20)
                INSERT INTO [FormFields] ([Id], [AssignedRole], [DisplayOrder], [FieldType], [IsRequired], [Label], [ParentFieldId], [SectionId])
                VALUES (20, N'SeniorManager', 1, N'textarea', 1, N'1. Đánh giá tổng thể về kết quả công việc', NULL, 6);
                """);

            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM [FormFields] WHERE [Id] = 21)
                INSERT INTO [FormFields] ([Id], [AssignedRole], [DisplayOrder], [FieldType], [IsRequired], [Label], [ParentFieldId], [SectionId])
                VALUES (21, N'SeniorManager', 2, N'textarea', 1, N'2. Nhận xét về thái độ, tinh thần trách nhiệm', NULL, 6);
                """);

            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM [FormFields] WHERE [Id] = 22)
                INSERT INTO [FormFields] ([Id], [AssignedRole], [DisplayOrder], [FieldType], [IsRequired], [Label], [ParentFieldId], [SectionId])
                VALUES (22, N'SeniorManager', 3, N'textarea', 0, N'3. Điều chỉnh / kiến nghị (nếu có)', NULL, 6);
                """);

            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM [FormFields] WHERE [Id] = 23)
                INSERT INTO [FormFields] ([Id], [AssignedRole], [DisplayOrder], [FieldType], [IsRequired], [Label], [ParentFieldId], [SectionId])
                VALUES (23, N'SeniorManager', 4, N'textarea', 1, N'4. Quyết định phê duyệt cuối cùng', NULL, 6);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(table: "FormFields", keyColumn: "Id", keyValue: 23);
            migrationBuilder.DeleteData(table: "FormFields", keyColumn: "Id", keyValue: 22);
            migrationBuilder.DeleteData(table: "FormFields", keyColumn: "Id", keyValue: 21);
            migrationBuilder.DeleteData(table: "FormFields", keyColumn: "Id", keyValue: 20);
            migrationBuilder.DeleteData(table: "FormSections", keyColumn: "Id", keyValue: 6);
        }
    }
}
