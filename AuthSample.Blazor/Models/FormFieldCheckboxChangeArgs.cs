namespace AuthSample.Blazor.Models;

public sealed class FormFieldCheckboxChangeArgs
{
    public FormFieldCheckboxChangeArgs(EvaluationSectionDto section, FormFieldValueDto field, bool value)
    {
        Section = section;
        Field = field;
        Value = value;
    }

    public EvaluationSectionDto Section { get; }
    public FormFieldValueDto Field { get; }
    public bool Value { get; }
}
