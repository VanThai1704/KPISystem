namespace AuthSample.Api.Models;

/// <summary>
/// Định nghĩa các loại biểu mẫu KPI (NV, QLCT, QLCC) và cấu hình luồng phê duyệt.
/// </summary>
public sealed class FormTemplate
{
    public int Id { get; set; }

    /// <summary>Tên biểu mẫu.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Đối tượng áp dụng (employee / mid_manager / senior_manager).</summary>
    public string TargetRole { get; set; } = string.Empty;

    /// <summary>Workflow tương ứng.</summary>
    public int WorkflowId { get; set; }

    /// <summary>Bước QLTT chấm điểm có bắt buộc không.</summary>
    public bool RequiresDirectMgr { get; set; } = true;

    /// <summary>Bước HR chấm điểm có bắt buộc không.</summary>
    public bool RequiresHr { get; set; }

    /// <summary>Bước QLCC phê duyệt có bắt buộc không.</summary>
    public bool RequiresSeniorMgr { get; set; } = true;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public WorkflowTemplate Workflow { get; set; } = null!;
    public ICollection<FormSection> Sections { get; set; } = new List<FormSection>();
    public ICollection<ApproverPermission> ApproverPermissions { get; set; } = new List<ApproverPermission>();
    public ICollection<Evaluation> Evaluations { get; set; } = new List<Evaluation>();
}
