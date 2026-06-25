using AuthSample.Blazor.Models;

namespace AuthSample.Blazor.Helpers;

/// <summary>Pre-check mục I trên UI (luật giống API EvaluationPurposeValidation).</summary>
internal static class EvaluationPurposeValidation
{
    public const string IncompleteMessagePrefix =
        "Chưa chọn đủ mục đích đánh giá (mục I). Mỗi mục phải tích a hoặc b. Còn thiếu: ";

    public static string? ValidateEvaluation(EvaluationDto evaluation, string role)
    {
        foreach (var section in evaluation.Sections.Where(s =>
                     string.Equals(s.SectionType, "freetext", StringComparison.OrdinalIgnoreCase)))
        {
            if (!IsPurposeStyleSection(section))
                continue;

            if (!section.FormFields.Any(f =>
                    string.Equals(f.AssignedRole, role, StringComparison.OrdinalIgnoreCase)))
                continue;

            var missing = GetIncompleteGroupLabels(section, role);
            if (missing.Count == 0)
                continue;

            var preview = string.Join("; ", missing.Take(4));
            if (missing.Count > 4)
                preview += "...";

            return IncompleteMessagePrefix + preview;
        }

        return null;
    }

    public static bool IsPurposeStyleSection(EvaluationSectionDto section)
    {
        if (section.SectionName.Contains("MỤC ĐÍCH", StringComparison.OrdinalIgnoreCase))
            return true;

        var rootGroups = section.FormFields
            .Where(f => f.ParentFieldId == null
                        && string.Equals(f.FieldType, "group", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (rootGroups.Count != 4)
            return false;

        return rootGroups.All(g =>
            section.FormFields.Count(c => c.ParentFieldId == g.FormFieldId
                                          && string.Equals(c.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase)) == 2);
    }

    private static List<string> GetIncompleteGroupLabels(EvaluationSectionDto section, string role)
    {
        var missing = new List<string>();

        var choiceParentIds = section.FormFields
            .Where(f => f.ParentFieldId != null
                        && string.Equals(f.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase)
                        && string.Equals(f.AssignedRole, role, StringComparison.OrdinalIgnoreCase))
            .GroupBy(f => f.ParentFieldId!.Value)
            .Where(g => g.Count() >= 2)
            .Select(g => g.Key)
            .Where(parentId => !IsOptionalPurposeParent(section, parentId));

        foreach (var parentId in choiceParentIds)
        {
            if (CountCheckedInGroup(section, parentId, role) == 1)
                continue;

            var label = section.FormFields.FirstOrDefault(f => f.FormFieldId == parentId)?.Label;
            missing.Add(string.IsNullOrWhiteSpace(label) ? $"Mục #{parentId}" : label);
        }

        if (missing.Count > 0)
            return missing;

        foreach (var field in section.FormFields.Where(f =>
                     f.ParentFieldId == null
                     && string.Equals(f.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase)
                     && string.Equals(f.AssignedRole, role, StringComparison.OrdinalIgnoreCase)
                     && !IsOptionalPurposeItem(f.Label)
                     && !IsCheckboxChecked(f)))
        {
            missing.Add(field.Label);
        }

        return missing;
    }

    private static bool IsOptionalPurposeItem(string? label)
    {
        if (string.IsNullOrWhiteSpace(label))
            return false;

        var t = label.TrimStart();
        return t.StartsWith("5.", StringComparison.Ordinal)
               || t.StartsWith("5 ", StringComparison.Ordinal)
               || t.StartsWith("6.", StringComparison.Ordinal)
               || t.StartsWith("6 ", StringComparison.Ordinal);
    }

    private static bool IsOptionalPurposeParent(EvaluationSectionDto section, int parentFieldId)
    {
        var label = section.FormFields.FirstOrDefault(f => f.FormFieldId == parentFieldId)?.Label;
        return IsOptionalPurposeItem(label);
    }

    private static bool IsCheckboxChecked(FormFieldValueDto field) =>
        string.Equals(field.Value, "true", StringComparison.OrdinalIgnoreCase);

    private static int CountCheckedInGroup(EvaluationSectionDto section, int groupFieldId, string role) =>
        section.FormFields.Count(f =>
            f.ParentFieldId == groupFieldId
            && string.Equals(f.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase)
            && string.Equals(f.AssignedRole, role, StringComparison.OrdinalIgnoreCase)
            && IsCheckboxChecked(f));
}
