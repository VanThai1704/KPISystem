using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Data;

/// <summary>
/// Section I. MỤC ĐÍCH ĐÁNH GIÁ — phiếu nhân viên (BM_NV).
/// Mục 6: checkbox + ô text; mục 7: nhóm a/b (có dấu :) + ô text khi chọn.
/// </summary>
public static class EvaluationPurposeSectionEnsurer
{
    public const string PurposeItem6Label =
        "6. Đánh giá mức độ hoàn thành công việc để chi trả tiền thưởng định kỳ";

    public const string PurposeItem6DetailLabel = "Nội dung đánh giá / ghi chú (nếu có):";

    public const string PurposeItem7Label = "7. Đánh giá đề xuất chấm dứt HĐLĐ";

    public const string PurposeItem7OptionA = "a) Đồng ý:";

    public const string PurposeItem7OptionB = "b) Không đồng ý:";

    public const string PurposeItem7DetailLabel = "Ghi chú:";

    private const int EmployeeTemplateId = 1;

    public static void Ensure(ApplicationDbContext db)
    {
        // EF không dịch Contains(..., StringComparison) — lọc tên section trên client.
        var purposeSection = db.FormSections
            .Where(s => s.TemplateId == EmployeeTemplateId)
            .ToList()
            .FirstOrDefault(s => s.SectionName.Contains("MỤC ĐÍCH", StringComparison.OrdinalIgnoreCase));

        if (purposeSection == null)
        {
            CreatePurposeSection(db);
            return;
        }

        var changed = false;
        changed |= EnsurePurposeItem6(db, purposeSection);
        changed |= EnsurePurposeItem7(db, purposeSection);

        if (changed)
            db.SaveChanges();
    }

    private static void CreatePurposeSection(ApplicationDbContext db)
    {
        var minOrder = db.FormSections.AsNoTracking()
            .Where(s => s.TemplateId == EmployeeTemplateId)
            .Select(s => (int?)s.DisplayOrder)
            .Min() ?? 1;

        var section = new FormSection
        {
            TemplateId = EmployeeTemplateId,
            SectionName = "I. MỤC ĐÍCH ĐÁNH GIÁ",
            SectionType = "freetext",
            EvaluatedBy = RoleConstants.Employee,
            Weight = 0.00m,
            DisplayOrder = minOrder > 0 ? minOrder - 1 : 0
        };
        db.FormSections.Add(section);
        db.SaveChanges();

        var groups = new (string GroupLabel, string OptionA, string OptionB)[]
        {
            ("1. Đánh giá sau thử việc", "a) Ký HĐLĐ", "b) Không Ký HĐLĐ"),
            ("2. Đánh giá tái ký hợp đồng lao động", "a) Ký HĐLĐ", "b) Không Ký HĐLĐ"),
            ("3. Đánh giá để Bổ nhiệm", "a) Đồng ý", "b) Không đồng ý"),
            ("4. Đánh giá để Miễn nhiệm", "a) Đồng ý", "b) Không đồng ý")
        };

        var order = 1;
        foreach (var (groupLabel, optionA, optionB) in groups)
        {
            var group = AddField(db, section, groupLabel, "group", RoleConstants.Employee, order++, null, false);
            AddField(db, section, optionA, "checkbox", RoleConstants.Employee, 1, group, false);
            AddField(db, section, optionB, "checkbox", RoleConstants.Employee, 2, group, false);
        }

        SeedPurposeItem6(db, section, ref order);
        SeedPurposeItem7(db, section, ref order);

        db.SaveChanges();
    }

    private static bool EnsurePurposeItem6(ApplicationDbContext db, FormSection section)
    {
        var fields = db.FormFields
            .Where(f => f.SectionId == section.Id)
            .ToList();

        var item6 = fields.FirstOrDefault(f =>
            f.ParentFieldId == null
            && LabelMatchesItem6(f.Label));

        var changed = false;

        if (item6 == null)
        {
            var order = fields.Where(f => f.ParentFieldId == null).Select(f => f.DisplayOrder).DefaultIfEmpty(0).Max() + 1;
            SeedPurposeItem6(db, section, ref order);
            return true;
        }

        if (item6.Label != PurposeItem6Label)
        {
            item6.Label = PurposeItem6Label;
            changed = true;
        }

        if (!fields.Any(f => f.ParentFieldId == item6.Id && IsTextLike(f)))
        {
            AddField(db, section, PurposeItem6DetailLabel, "textarea", RoleConstants.Employee, 1, item6, false);
            changed = true;
        }

        return changed;
    }

    private static bool EnsurePurposeItem7(ApplicationDbContext db, FormSection section)
    {
        var fields = db.FormFields
            .Where(f => f.SectionId == section.Id)
            .ToList();

        var item7 = fields.FirstOrDefault(f =>
            f.ParentFieldId == null
            && LabelMatchesItem7(f.Label));

        var changed = false;

        if (item7 == null)
        {
            var order = fields.Where(f => f.ParentFieldId == null).Select(f => f.DisplayOrder).DefaultIfEmpty(0).Max() + 1;
            SeedPurposeItem7(db, section, ref order);
            return true;
        }

        if (item7.Label != PurposeItem7Label)
        {
            item7.Label = PurposeItem7Label;
            changed = true;
        }

        if (!string.Equals(item7.FieldType, "group", StringComparison.OrdinalIgnoreCase))
        {
            item7.FieldType = "group";
            changed = true;
        }

        changed |= EnsureItem7Option(fields, db, section, item7, PurposeItem7OptionA, true);
        changed |= EnsureItem7Option(fields, db, section, item7, PurposeItem7OptionB, false);

        return changed;
    }

    private static bool EnsureItem7Option(
        List<FormField> fields,
        ApplicationDbContext db,
        FormSection section,
        FormField item7,
        string optionLabel,
        bool isOptionA)
    {
        var option = fields.FirstOrDefault(f =>
            f.ParentFieldId == item7.Id
            && string.Equals(f.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase)
            && (isOptionA
                ? f.Label.StartsWith("a)", StringComparison.OrdinalIgnoreCase)
                : f.Label.StartsWith("b)", StringComparison.OrdinalIgnoreCase)));

        var changed = false;

        if (option == null)
        {
            option = AddField(db, section, optionLabel, "checkbox", RoleConstants.Employee, isOptionA ? 1 : 3, item7, false);
            AddField(db, section, PurposeItem7DetailLabel, "textarea", RoleConstants.Employee, 1, option, false);
            return true;
        }

        if (option.Label != optionLabel)
        {
            option.Label = optionLabel;
            changed = true;
        }

        if (!fields.Any(f => f.ParentFieldId == option.Id && IsTextLike(f)))
        {
            AddField(db, section, PurposeItem7DetailLabel, "textarea", RoleConstants.Employee, 1, option, false);
            changed = true;
        }

        return changed;
    }

    private static void SeedPurposeItem6(ApplicationDbContext db, FormSection section, ref int order)
    {
        var item6 = AddField(db, section, PurposeItem6Label, "checkbox", RoleConstants.Employee, order++, null, false);
        AddField(db, section, PurposeItem6DetailLabel, "textarea", RoleConstants.Employee, 1, item6, false);
    }

    private static void SeedPurposeItem7(ApplicationDbContext db, FormSection section, ref int order)
    {
        var item7 = AddField(db, section, PurposeItem7Label, "group", RoleConstants.Employee, order++, null, false);
        var optionA = AddField(db, section, PurposeItem7OptionA, "checkbox", RoleConstants.Employee, 1, item7, false);
        AddField(db, section, PurposeItem7DetailLabel, "textarea", RoleConstants.Employee, 1, optionA, false);
        var optionB = AddField(db, section, PurposeItem7OptionB, "checkbox", RoleConstants.Employee, 2, item7, false);
        AddField(db, section, PurposeItem7DetailLabel, "textarea", RoleConstants.Employee, 1, optionB, false);
    }

    private static bool LabelMatchesItem6(string? label) =>
        !string.IsNullOrWhiteSpace(label)
        && (label == PurposeItem6Label
            || label.Contains("chi trả tiền thưởng định kỳ", StringComparison.OrdinalIgnoreCase));

    private static bool LabelMatchesItem7(string? label) =>
        !string.IsNullOrWhiteSpace(label)
        && (label == PurposeItem7Label
            || label.Contains("chấm dứt HĐLĐ", StringComparison.OrdinalIgnoreCase)
            || label.Contains("chấm dứt HDLD", StringComparison.OrdinalIgnoreCase));

    private static bool IsTextLike(FormField field) =>
        string.Equals(field.FieldType, "text", StringComparison.OrdinalIgnoreCase)
        || string.Equals(field.FieldType, "textarea", StringComparison.OrdinalIgnoreCase);

    private static FormField AddField(
        ApplicationDbContext db,
        FormSection section,
        string label,
        string fieldType,
        string assignedRole,
        int displayOrder,
        FormField? parent,
        bool isRequired)
    {
        var field = new FormField
        {
            Section = section,
            ParentField = parent,
            Label = label,
            FieldType = fieldType,
            AssignedRole = assignedRole,
            DisplayOrder = displayOrder,
            IsRequired = isRequired
        };
        db.FormFields.Add(field);
        return field;
    }
}
