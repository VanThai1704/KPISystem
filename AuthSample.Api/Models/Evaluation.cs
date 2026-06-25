namespace AuthSample.Api.Models;

/// <summary>
/// Mỗi bản ghi là một phiếu đánh giá cụ thể cho một nhân viên trong một kỳ với một mẫu biểu nhất định.
/// </summary>
public sealed class Evaluation
{
    public int Id { get; set; }

    /// <summary>Người được đánh giá.</summary>
    public int EvaluateeId { get; set; }

    /// <summary>Loại biểu mẫu sử dụng.</summary>
    public int TemplateId { get; set; }

    /// <summary>Kỳ đánh giá.</summary>
    public int PeriodId { get; set; }

    /// <summary>Trạng thái: draft / in_progress / completed / rejected.</summary>
    public string Status { get; set; } = EvaluationStatusConstants.Draft;

    /// <summary>Tổng điểm cuối cùng (tính sau khi hoàn tất).</summary>
    public decimal? TotalScore { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Ngày hoàn tất phiếu.</summary>
    public DateTime? CompletedAt { get; set; }

    // Navigation
    public User Evaluatee { get; set; } = null!;
    public FormTemplate Template { get; set; } = null!;
    public EvaluationPeriod Period { get; set; } = null!;
    public ICollection<EvaluationStep> Steps { get; set; } = new List<EvaluationStep>();
    public ICollection<CriteriaScore> CriteriaScores { get; set; } = new List<CriteriaScore>();
    public ICollection<EvaluationFormFieldValue> FormFieldValues { get; set; } = new List<EvaluationFormFieldValue>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}
