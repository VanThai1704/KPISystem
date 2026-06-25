namespace AuthSample.Api.Models;

/// <summary>
/// Phân chia các mục trong biểu mẫu. Hỗ trợ section chấm điểm (criteria) và nhập liệu tự do (freetext).
/// </summary>
public sealed class FormSection
{
    public int Id { get; set; }

    /// <summary>Biểu mẫu chứa mục này.</summary>
    public int TemplateId { get; set; }

    /// <summary>Tên mục (Mục 1, Mục 2, ...).</summary>
    public string SectionName { get; set; } = string.Empty;

    /// <summary>Loại mục: criteria (chấm điểm) / freetext (nhập liệu tự do).</summary>
    public string SectionType { get; set; } = "criteria";

    /// <summary>Vai trò chấm điểm mục này.</summary>
    public string EvaluatedBy { get; set; } = string.Empty;

    /// <summary>Trọng số của section trong biểu mẫu (VD: 60.00). Tổng = 100.</summary>
    public decimal Weight { get; set; }

    /// <summary>Thứ tự hiển thị.</summary>
    public int DisplayOrder { get; set; }

    // Navigation
    public FormTemplate Template { get; set; } = null!;
    public ICollection<Criterion> Criteria { get; set; } = new List<Criterion>();
    public ICollection<FormField> FormFields { get; set; } = new List<FormField>();
}
