namespace AuthSample.Blazor.Helpers;

internal static class EvaluationFormFieldRules
{
    public static bool IsFieldValueMissing(string fieldType, string? value)
    {
        if (string.Equals(fieldType, "checkbox", StringComparison.OrdinalIgnoreCase))
            return !string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

        return string.IsNullOrWhiteSpace(value);
    }
}
