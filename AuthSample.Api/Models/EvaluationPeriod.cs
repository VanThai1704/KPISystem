namespace AuthSample.Api.Models;

/// <summary>
/// Định nghĩa các chu kỳ đánh giá theo tháng, quý hoặc năm.
/// </summary>
public sealed class EvaluationPeriod
{
    public int Id { get; set; }

    /// <summary>Tên kỳ (VD: Quý 1 2025).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Loại kỳ: monthly / quarterly / yearly.</summary>
    public string PeriodType { get; set; } = string.Empty;

    /// <summary>Ngày bắt đầu kỳ.</summary>
    public DateOnly StartDate { get; set; }

    /// <summary>Ngày kết thúc kỳ.</summary>
    public DateOnly EndDate { get; set; }

    /// <summary>Kỳ đánh giá đang diễn ra.</summary>
    public bool IsActive { get; set; } = true;

    // Navigation
    public ICollection<Evaluation> Evaluations { get; set; } = new List<Evaluation>();
}
