namespace AuthSample.Api.Models;

/// <summary>
/// Định nghĩa các mẫu workflow KPI và cấu hình tổng thể thang điểm 100.
/// </summary>
public sealed class WorkflowTemplate
{
    public int Id { get; set; }

    /// <summary>Tên workflow (VD: Quy trình NV – QLTT – QLCC).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Mô tả tổng quát mục đích, phạm vi áp dụng.</summary>
    public string? Description { get; set; }

    /// <summary>Đối tượng áp dụng: employee / mid_manager / senior_manager.</summary>
    public string TargetRole { get; set; } = string.Empty;

    /// <summary>Tổng trọng số quy về thang 100 điểm.</summary>
    public decimal TotalWeight { get; set; } = 100.00m;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation
    public ICollection<WorkflowStep> Steps { get; set; } = new List<WorkflowStep>();
    public ICollection<FormTemplate> FormTemplates { get; set; } = new List<FormTemplate>();
}
