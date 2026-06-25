namespace AuthSample.Api.Models;

/// <summary>
/// Các tiêu chí cụ thể trong từng mục (section_type = criteria) của biểu mẫu.
/// </summary>
public sealed class Criterion
{
    public int Id { get; set; }

    /// <summary>Mục chứa tiêu chí.</summary>
    public int SectionId { get; set; }

    /// <summary>Tên tiêu chí.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Mô tả chi tiết tiêu chí.</summary>
    public string? Description { get; set; }

    /// <summary>Điểm tối đa.</summary>
    public decimal MaxScore { get; set; }

    /// <summary>Trọng số của tiêu chí trong section (VD: 30.00). Tổng trong 1 section = 100.</summary>
    public decimal Weight { get; set; }

    /// <summary>Thứ tự hiển thị.</summary>
    public int DisplayOrder { get; set; }

    // Navigation
    public FormSection Section { get; set; } = null!;
    public ICollection<CriteriaScore> Scores { get; set; } = new List<CriteriaScore>();
}
