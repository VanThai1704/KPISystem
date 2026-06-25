using AuthSample.Blazor.Models;

namespace AuthSample.Blazor.Helpers;

/// <summary>
/// Mục 5 — Đánh giá để đề xuất điều chỉnh lương: khi tích mục cha phải chọn ≥1 mục con (checkbox)
/// và mỗi mục con được tích phải điền đủ nội dung text/textarea liên quan.
/// </summary>
public static class KpiSalaryAdjustmentValidation
{
    public static bool IsSalaryAdjustmentParent(FormFieldValueDto field) =>
        field.ParentFieldId == null
        && string.Equals(field.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase)
        && field.Label.Contains("điều chỉnh lương", StringComparison.OrdinalIgnoreCase);

    public static bool IsCheckboxChecked(FormFieldValueDto field) =>
        string.Equals(field.Value, "true", StringComparison.OrdinalIgnoreCase);

    public static bool IsTextLikeField(FormFieldValueDto field) =>
        string.Equals(field.FieldType, "text", StringComparison.OrdinalIgnoreCase)
        || string.Equals(field.FieldType, "textarea", StringComparison.OrdinalIgnoreCase);

    public static bool IsSalaryLevelField(FormFieldValueDto field) =>
        IsTextLikeField(field)
        && field.Label.Contains("Mức lương đề xuất", StringComparison.OrdinalIgnoreCase);

    /// <summary>Field enabled when every checkbox ancestor in the chain is checked.</summary>
    public static bool IsFieldEnabled(EvaluationSectionDto section, FormFieldValueDto field)
    {
        if (!field.ParentFieldId.HasValue)
            return true;

        var parent = section.FormFields.FirstOrDefault(f => f.FormFieldId == field.ParentFieldId.Value);
        if (parent == null)
            return true;

        if (string.Equals(parent.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase)
            && !IsCheckboxChecked(parent))
            return false;

        return IsFieldEnabled(section, parent);
    }

    public static string? GetSalaryAdjustmentError(EvaluationDto evaluation, string activeStepRole)
    {
        foreach (var section in evaluation.Sections.Where(s =>
                     string.Equals(s.SectionType, "freetext", StringComparison.OrdinalIgnoreCase)))
        {
            var parent = section.FormFields.FirstOrDefault(f =>
                string.Equals(f.AssignedRole, activeStepRole, StringComparison.OrdinalIgnoreCase)
                && IsSalaryAdjustmentParent(f));

            if (parent == null || !IsCheckboxChecked(parent))
                continue;

            var errors = ValidateCheckedBlock(section, parent);
            if (errors.Count == 0)
                continue;

            var preview = string.Join("; ", errors.Take(4));
            if (errors.Count > 4)
                preview += "...";
            return $"Mục 5 (điều chỉnh lương): {preview}";
        }

        return null;
    }

    private static List<string> ValidateCheckedBlock(EvaluationSectionDto section, FormFieldValueDto parent)
    {
        var errors = new List<string>();
        var children = GetDirectChildren(section, parent.FormFieldId);

        var childCheckboxes = children
            .Where(f => string.Equals(f.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (childCheckboxes.Count > 0 && !childCheckboxes.Any(IsCheckboxChecked))
        {
            errors.Add("phải chọn ít nhất một mục con (a/b/c/d…)");
        }

        foreach (var field in children)
        {
            if (IsSalaryLevelField(field) && string.IsNullOrWhiteSpace(field.Value))
                errors.Add(field.Label);
        }

        foreach (var checkbox in childCheckboxes.Where(IsCheckboxChecked))
        {
            var linked = GetLinkedTextFields(section, children, checkbox);
            foreach (var textField in linked.Where(f => string.IsNullOrWhiteSpace(f.Value)))
                errors.Add(textField.Label);
        }

        return errors;
    }

    private static List<FormFieldValueDto> GetDirectChildren(EvaluationSectionDto section, int parentFieldId) =>
        section.FormFields
            .Where(f => f.ParentFieldId == parentFieldId)
            .OrderBy(f => f.DisplayOrder)
            .ToList();

    private static List<FormFieldValueDto> GetLinkedTextFields(
        EvaluationSectionDto section,
        List<FormFieldValueDto> siblings,
        FormFieldValueDto checkbox)
    {
        var nested = section.FormFields
            .Where(f => f.ParentFieldId == checkbox.FormFieldId && IsTextLikeField(f))
            .OrderBy(f => f.DisplayOrder)
            .ToList();

        if (nested.Count > 0)
            return nested;

        var result = new List<FormFieldValueDto>();
        var found = false;
        foreach (var field in siblings)
        {
            if (field.FormFieldId == checkbox.FormFieldId)
            {
                found = true;
                continue;
            }

            if (!found)
                continue;

            if (string.Equals(field.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase))
                break;

            if (IsTextLikeField(field))
                result.Add(field);
        }

        return result;
    }

    public static void ClearDescendantsWhenUnchecked(EvaluationSectionDto section, FormFieldValueDto parent) =>
        ClearSubtree(section, parent.FormFieldId);

    private static void ClearSubtree(EvaluationSectionDto section, int parentFieldId)
    {
        foreach (var child in section.FormFields.Where(f => f.ParentFieldId == parentFieldId).ToList())
        {
            if (string.Equals(child.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase))
                child.Value = "false";
            else
                child.Value = string.Empty;

            ClearSubtree(section, child.FormFieldId);
        }
    }
}
