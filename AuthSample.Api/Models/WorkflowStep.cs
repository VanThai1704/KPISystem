namespace AuthSample.Api.Models;

/// <summary>
/// Mỗi bước trong một workflow template, mang trọng số điểm riêng.
/// </summary>
public sealed class WorkflowStep
{
    public int Id { get; set; }

    /// <summary>Template chứa bước này.</summary>
    public int WorkflowId { get; set; }

    /// <summary>Thứ tự thực hiện (1, 2, 3…).</summary>
    public int StepOrder { get; set; }

    /// <summary>Tên bước (VD: Nhân viên tự đánh giá, QLTT chấm điểm).</summary>
    public string StepName { get; set; } = string.Empty;

    /// <summary>Mô tả chi tiết nội dung, trách nhiệm.</summary>
    public string? StepDescription { get; set; }

    /// <summary>Vai trò thực hiện bước: employee / direct_manager / hr / senior_manager.</summary>
    public string AssignedRole { get; set; } = string.Empty;

    /// <summary>Trọng số điểm trên tổng 100 (VD: 20.00, 50.00).</summary>
    public decimal Weight { get; set; }

    /// <summary>Ghi chú ý nghĩa trọng số.</summary>
    public string? WeightNote { get; set; }

    /// <summary>Bước bắt buộc hay có thể bỏ qua.</summary>
    public bool IsRequired { get; set; } = true;

    /// <summary>Người thực hiện bước này có quyền từ chối phiếu không.</summary>
    public bool CanReject { get; set; }

    /// <summary>Số ngày tối đa để hoàn thành bước (SLA).</summary>
    public int? DueDays { get; set; }

    // Navigation
    public WorkflowTemplate Workflow { get; set; } = null!;
    public ICollection<EvaluationStep> EvaluationSteps { get; set; } = new List<EvaluationStep>();
}
