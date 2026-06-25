using AuthSample.Api.Models;

namespace AuthSample.Api.Services;

internal static class EvaluationSalaryAdjustmentValidation
{
    private static bool IsSalaryAdjustmentParent(FormField field) =>
        field.ParentFieldId == null
        && string.Equals(field.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase)
        && field.Label.Contains("điều chỉnh lương", StringComparison.OrdinalIgnoreCase);

    private static bool IsCheckboxChecked(string? value) =>
        string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

    private static bool IsTextLike(FormField field) =>
        string.Equals(field.FieldType, "text", StringComparison.OrdinalIgnoreCase)
        || string.Equals(field.FieldType, "textarea", StringComparison.OrdinalIgnoreCase);

    private static bool IsSalaryLevelField(FormField field) =>
        IsTextLike(field)
        && field.Label.Contains("Mức lương đề xuất", StringComparison.OrdinalIgnoreCase);

    private static string? GetValue(ICollection<EvaluationFormFieldValue> values, int fieldId) =>
        values.FirstOrDefault(v => v.FormFieldId == fieldId)?.Value;

    public static string? Validate(Evaluation evaluation, string role)
    {
        foreach (var section in evaluation.Template.Sections.Where(s =>
                     string.Equals(s.SectionType, "freetext", StringComparison.OrdinalIgnoreCase)))
        {
            var fields = section.FormFields.ToList();
            var parent = fields.FirstOrDefault(f =>
                string.Equals(f.AssignedRole, role, StringComparison.OrdinalIgnoreCase)
                && IsSalaryAdjustmentParent(f));

            if (parent == null)
                continue;

            var parentValue = GetValue(evaluation.FormFieldValues, parent.Id);
            if (!IsCheckboxChecked(parentValue))
                continue;

            var errors = ValidateCheckedBlock(fields, evaluation.FormFieldValues, parent);
            if (errors.Count == 0)
                continue;

            var preview = string.Join("; ", errors.Take(4));
            if (errors.Count > 4)
                preview += "...";
            return $"Mục 5 (điều chỉnh lương): {preview}";
        }

        return null;
    }

    private static List<string> ValidateCheckedBlock(
        List<FormField> fields,
        ICollection<EvaluationFormFieldValue> values,
        FormField parent)
    {
        var errors = new List<string>();
        var children = fields.Where(f => f.ParentFieldId == parent.Id).OrderBy(f => f.DisplayOrder).ToList();

        var childCheckboxes = children
            .Where(f => string.Equals(f.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (childCheckboxes.Count > 0
            && !childCheckboxes.Any(cb => IsCheckboxChecked(GetValue(values, cb.Id))))
        {
            errors.Add("phải chọn ít nhất một mục con (a/b/c/d…)");
        }

        foreach (var field in children)
        {
            if (IsSalaryLevelField(field) && string.IsNullOrWhiteSpace(GetValue(values, field.Id)))
                errors.Add(field.Label);
        }

        foreach (var checkbox in childCheckboxes)
        {
            if (!IsCheckboxChecked(GetValue(values, checkbox.Id)))
                continue;

            foreach (var textField in GetLinkedTextFields(fields, children, checkbox))
            {
                if (string.IsNullOrWhiteSpace(GetValue(values, textField.Id)))
                    errors.Add(textField.Label);
            }
        }

        return errors;
    }

    private static List<FormField> GetLinkedTextFields(
        List<FormField> allFields,
        List<FormField> siblings,
        FormField checkbox)
    {
        var nested = allFields
            .Where(f => f.ParentFieldId == checkbox.Id && IsTextLike(f))
            .OrderBy(f => f.DisplayOrder)
            .ToList();

        if (nested.Count > 0)
            return nested;

        var result = new List<FormField>();
        var found = false;
        foreach (var field in siblings)
        {
            if (field.Id == checkbox.Id)
            {
                found = true;
                continue;
            }

            if (!found)
                continue;

            if (string.Equals(field.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase))
                break;

            if (IsTextLike(field))
                result.Add(field);
        }

        return result;
    }

    public static bool IsFieldVisibleByAncestors(
        ICollection<FormField> allFields,
        FormField field,
        ICollection<EvaluationFormFieldValue> values)
    {
        if (field.ParentFieldId is not int parentId)
            return true;

        var parent = allFields.FirstOrDefault(f => f.Id == parentId);
        if (parent == null)
            return true;

        if (string.Equals(parent.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase))
        {
            var parentValue = values.FirstOrDefault(v => v.FormFieldId == parentId)?.Value;
            if (!IsCheckboxChecked(parentValue))
                return false;
        }

        return IsFieldVisibleByAncestors(allFields, parent, values);
    }
}
