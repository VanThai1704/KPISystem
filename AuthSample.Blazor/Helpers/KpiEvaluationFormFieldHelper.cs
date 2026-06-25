using AuthSample.Blazor.Models;

namespace AuthSample.Blazor.Helpers;

public static class KpiEvaluationFormFieldHelper
{
    public static void ApplyCheckboxChange(EvaluationSectionDto section, FormFieldValueDto field, bool value)
    {
        field.Value = value ? "true" : "false";

        if (!value)
        {
            if (string.Equals(field.FieldType, "checkbox", StringComparison.OrdinalIgnoreCase))
                KpiSalaryAdjustmentValidation.ClearDescendantsWhenUnchecked(section, field);
            return;
        }

        if (!field.ParentFieldId.HasValue)
            return;

        var parentField = section.FormFields.FirstOrDefault(f => f.FormFieldId == field.ParentFieldId.Value);
        if (parentField == null || !string.Equals(parentField.FieldType, "group", StringComparison.OrdinalIgnoreCase))
            return;

        foreach (var other in section.FormFields.Where(f =>
                     f.ParentFieldId == field.ParentFieldId
                     && f.FormFieldId != field.FormFieldId
                     && f.FieldType == "checkbox"))
        {
            other.Value = "false";
        }
    }
}
