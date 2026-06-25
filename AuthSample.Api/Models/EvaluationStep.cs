namespace AuthSample.Api.Models;

/// <summary>
/// Mỗi bước trong workflow phê duyệt của một phiếu đánh giá.
/// </summary>
public sealed class EvaluationStep
{
    public int Id { get; set; }

    /// <summary>Phiếu đánh giá liên quan.</summary>
    public int EvaluationId { get; set; }

    /// <summary>Bước định nghĩa trong workflow template (để lấy weight).</summary>
    public int WorkflowStepId { get; set; }

    /// <summary>Tên bước (VD: QLTT chấm điểm, HR đánh giá).</summary>
    public string StepName { get; set; } = string.Empty;

    /// <summary>Người thực hiện bước này.</summary>
    public int? AssigneeId { get; set; }

    /// <summary>Trạng thái: pending / in_progress / completed / skipped.</summary>
    public string Status { get; set; } = EvaluationStatusConstants.Pending;

    /// <summary>Thứ tự bước trong luồng.</summary>
    public int StepOrder { get; set; }

    /// <summary>Hạn chót hoàn thành.</summary>
    public DateTime? DueAt { get; set; }

    /// <summary>Thời điểm hoàn thành thực tế.</summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>Lý do trả về (khi status = rejected).</summary>
    public string? RejectReason { get; set; }

    // Navigation
    public Evaluation Evaluation { get; set; } = null!;
    public WorkflowStep WorkflowStep { get; set; } = null!;
    public User? Assignee { get; set; }
    public ICollection<CriteriaScore> CriteriaScores { get; set; } = new List<CriteriaScore>();
}
