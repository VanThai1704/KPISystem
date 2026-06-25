using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Data;

/// <summary>
/// Bổ sung seed mẫu phiếu KPI khi DB đã migrate nhưng thiếu section/field (tránh lỗi PK trùng khi chạy lại migration cũ).
/// </summary>
public static class FormTemplateSeedEnsurer
{
    public static void Ensure(ApplicationDbContext db)
    {
        if (!db.FormSections.AsNoTracking().Any(s => s.Id == 6))
        {
            db.FormSections.Add(new FormSection
            {
                Id = 6,
                TemplateId = 1,
                SectionName = "6. Quản lý cấp cao đánh giá",
                SectionType = "freetext",
                EvaluatedBy = RoleConstants.SeniorManager,
                Weight = 0.00m,
                DisplayOrder = 6
            });
        }

        EnsureField(db, new FormField
        {
            Id = 20,
            SectionId = 6,
            Label = "1. Đánh giá tổng thể về kết quả công việc",
            FieldType = "textarea",
            AssignedRole = RoleConstants.SeniorManager,
            DisplayOrder = 1,
            IsRequired = true
        });
        EnsureField(db, new FormField
        {
            Id = 21,
            SectionId = 6,
            Label = "2. Nhận xét về thái độ, tinh thần trách nhiệm",
            FieldType = "textarea",
            AssignedRole = RoleConstants.SeniorManager,
            DisplayOrder = 2,
            IsRequired = true
        });
        EnsureField(db, new FormField
        {
            Id = 22,
            SectionId = 6,
            Label = "3. Điều chỉnh / kiến nghị (nếu có)",
            FieldType = "textarea",
            AssignedRole = RoleConstants.SeniorManager,
            DisplayOrder = 3,
            IsRequired = false
        });
        EnsureField(db, new FormField
        {
            Id = 23,
            SectionId = 6,
            Label = "4. Quyết định phê duyệt cuối cùng",
            FieldType = "textarea",
            AssignedRole = RoleConstants.SeniorManager,
            DisplayOrder = 4,
            IsRequired = true
        });

        db.SaveChanges();
    }

    private static void EnsureField(ApplicationDbContext db, FormField field)
    {
        if (!db.FormFields.AsNoTracking().Any(f => f.Id == field.Id))
            db.FormFields.Add(field);
    }
}
