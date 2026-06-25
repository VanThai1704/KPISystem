namespace AuthSample.Api.Models;

/// <summary>
/// Lưu vết toàn bộ thay đổi trên phiếu đánh giá.
/// </summary>
public sealed class AuditLog
{
    public int Id { get; set; }
    public int EvaluationId { get; set; }
    public int ActorId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? BeforeData { get; set; }
    public string? AfterData { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public Evaluation Evaluation { get; set; } = null!;
    public User Actor { get; set; } = null!;
}
