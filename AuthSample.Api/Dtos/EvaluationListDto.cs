namespace AuthSample.Api.Dtos;

public sealed class EvaluationListDto
{
    public int Id { get; set; }
    public int EvaluateeId { get; set; }
    public string EvaluateeName { get; set; } = string.Empty;
    public string? EvaluateeCode { get; set; }
    public string? EvaluateeDepartment { get; set; }
    public string? EvaluateeTitle { get; set; }
    public string TemplateName { get; set; } = string.Empty;
    public string TemplateTargetRole { get; set; } = string.Empty;
    public string PeriodName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string NextAssigneeRole { get; set; } = string.Empty;
    /// <summary>Tên bước đang chờ xử lý (dùng cho trang chờ duyệt).</summary>
    public string? PendingStepName { get; set; }
    public decimal? TotalScore { get; set; }
    public DateTime CreatedAt { get; set; }
}
