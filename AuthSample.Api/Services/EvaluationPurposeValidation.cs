using AuthSample.Api.Models;

namespace AuthSample.Api.Services;

internal readonly record struct PurposeFieldSnapshot(
    int Id,
    int? ParentFieldId,
    string Label,
    string FieldType,
    string AssignedRole);

internal readonly record struct PurposeValueSnapshot(int FormFieldId, string? Value);

/// <summary>Mục I — validate trên API (nguồn chính).</summary>
internal static class EvaluationPurposeValidation
{
    public const string IncompleteMessagePrefix =
        "Chưa chọn đủ mục đích đánh giá (mục I). Mỗi mục phải tích a hoặc b. Còn thiếu: ";

    public static string? ValidateEvaluation(Evaluation evaluation, string role)
    {
        var values = evaluation.FormFieldValues
            .Select(v => new PurposeValueSnapshot(v.FormFieldId, v.Value))
            .ToList();

        var sections = evaluation.Template.Sections.Select(s => (
            s.SectionName,
            s.SectionType,
            (IReadOnlyList<PurposeFieldSnapshot>)s.FormFields
                .Select(f => new PurposeFieldSnapshot(
                    f.Id, f.ParentFieldId, f.Label, f.FieldType, f.AssignedRole))
                .ToList()));

        return ValidateFreetextSections(sections, values, role);
    }

    public static string? ValidateFreetextSections(
        IEnumerable<(string SectionName, string SectionType, IReadOnlyList<PurposeFieldSnapshot> Fields)> sections,
        IReadOnlyList<PurposeValueSnapshot> values,
        string role)
    {
        foreach (var (name, type, fields) in sections)
        {
            if (!string.Equals(type, "freetext", StringComparison.OrdinalIgnoreCase))
                continue;

            var error = ValidateSection(name, fields, values, role);
            if (error != null)
                return error;
        }

        return null;
    }

    private static string? ValidateSection(
        string sectionName,
        IReadOnlyList<PurposeFieldSnapshot> fields,
        IReadOnlyList<PurposeValueSnapshot> values,
        string role)
    {
        if (!IsPurposeStyleSection(sectionName, fields))
            return null;

        if (!fields.Any(f => string.Equals(f.AssignedRole, role, StringComparison.OrdinalIgnoreCase)))
            return null;

        var missing = GetIncompleteGroupLabels(fields, values, role);
        if (missing.Count == 0)
            return null;

        var preview = string.Join("; ", missing.Take(4));
        if (missing.Count > 4)
            preview += "...";

        return IncompleteMessagePrefix + preview;
    }

    private static bool IsPurposeStyleSection(string sectionName, IReadOnlyList<PurposeFieldSnapshot> fields)
    {
        if (sectionName.Contains("MỤC ĐÍCH", StringComparison.OrdinalIgnoreCase))
            return true;

        var rootGroups = fields
            .Where(f => f.ParentFieldId == null
                        && string.Equals(f.FieldType, "group", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (rootGroups.Count != 4)
            return false;

        return rootGroups.All(g =>
            fields.Count(c => c.ParentFieldId == g.Id
                              && string.Equals(c.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase)) == 2);
    }

    private static List<string> GetIncompleteGroupLabels(
        IReadOnlyList<PurposeFieldSnapshot> fields,
        IReadOnlyList<PurposeValueSnapshot> values,
        string role)
    {
        var missing = new List<string>();

        var choiceParentIds = fields
            .Where(f => f.ParentFieldId != null
                        && string.Equals(f.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase)
                        && string.Equals(f.AssignedRole, role, StringComparison.OrdinalIgnoreCase))
            .GroupBy(f => f.ParentFieldId!.Value)
            .Where(g => g.Count() >= 2)
            .Select(g => g.Key)
            .Where(parentId => !IsOptionalPurposeParent(fields, parentId));

        foreach (var parentId in choiceParentIds)
        {
            if (CountCheckedInGroup(fields, values, parentId, role) == 1)
                continue;

            var label = fields.FirstOrDefault(f => f.Id == parentId).Label;
            missing.Add(string.IsNullOrWhiteSpace(label) ? $"Mục #{parentId}" : label);
        }

        if (missing.Count > 0)
            return missing;

        foreach (var field in fields.Where(f =>
                     f.ParentFieldId == null
                     && string.Equals(f.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase)
                     && string.Equals(f.AssignedRole, role, StringComparison.OrdinalIgnoreCase)
                     && !IsOptionalPurposeItem(f.Label)))
        {
            var value = values.FirstOrDefault(v => v.FormFieldId == field.Id).Value;
            if (!string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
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

    private static bool IsOptionalPurposeParent(IReadOnlyList<PurposeFieldSnapshot> fields, int parentFieldId)
    {
        var label = fields.FirstOrDefault(f => f.Id == parentFieldId).Label;
        return IsOptionalPurposeItem(label);
    }

    private static int CountCheckedInGroup(
        IReadOnlyList<PurposeFieldSnapshot> fields,
        IReadOnlyList<PurposeValueSnapshot> values,
        int groupFieldId,
        string role) =>
        fields.Count(f =>
        {
            if (f.ParentFieldId != groupFieldId
                || !string.Equals(f.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase)
                || !string.Equals(f.AssignedRole, role, StringComparison.OrdinalIgnoreCase))
                return false;

            var value = values.FirstOrDefault(v => v.FormFieldId == f.Id).Value;
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
        });
}
