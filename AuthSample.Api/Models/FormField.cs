namespace AuthSample.Api.Models;

/// <summary>
/// Dùng cho các section có section_type = freetext.
/// Hỗ trợ cấu trúc mục con qua parent_field_id.
/// </summary>
public sealed class FormField
{
    public int Id { get; set; }

    /// <summary>Section chứa field này (section_type = freetext).</summary>
    public int SectionId { get; set; }

    /// <summary>Field cha — null = mục gốc. VD: 5.1, 5.2 là con của mục 5.</summary>
    public int? ParentFieldId { get; set; }

    /// <summary>Nhãn hiển thị (VD: 1. Những công việc đã đạt được...).</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Loại trường nhập: textarea / text / checkbox / ...</summary>
    public string FieldType { get; set; } = "textarea";

    /// <summary>Vai trò được phép nhập liệu (VD: employee).</summary>
    public string AssignedRole { get; set; } = string.Empty;

    /// <summary>Thứ tự hiển thị trong section.</summary>
    public int DisplayOrder { get; set; }

    /// <summary>Trường bắt buộc điền hay không.</summary>
    public bool IsRequired { get; set; }

    // Navigation
    public FormSection Section { get; set; } = null!;
    public FormField? ParentField { get; set; }
    public ICollection<FormField> ChildFields { get; set; } = new List<FormField>();
    public ICollection<EvaluationFormFieldValue> Values { get; set; } = new List<EvaluationFormFieldValue>();
}
