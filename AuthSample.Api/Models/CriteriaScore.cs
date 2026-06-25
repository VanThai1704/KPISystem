namespace AuthSample.Api.Models;

/// <summary>
/// Lưu điểm số và nhận xét cho từng tiêu chí, gắn với người chấm cụ thể.
/// </summary>
public sealed class CriteriaScore
{
    public int Id { get; set; }

    /// <summary>Phiếu đánh giá.</summary>
    public int EvaluationId { get; set; }

    /// <summary>Bước chấm điểm (biết ai chấm).</summary>
    public int StepId { get; set; }

    /// <summary>Tiêu chí được chấm.</summary>
    public int CriteriaId { get; set; }

    /// <summary>Điểm được chấm.</summary>
    public decimal Score { get; set; }

    /// <summary>Nhận xét của người chấm.</summary>
    public string? Comment { get; set; }

    public DateTime ScoredAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public Evaluation Evaluation { get; set; } = null!;
    public EvaluationStep Step { get; set; } = null!;
    public Criterion Criteria { get; set; } = null!;
}
