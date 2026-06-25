namespace AuthSample.Api.Models;

/// <summary>JSON lưu trong AuditLog.AfterData.</summary>
public sealed class EvaluationAuditPayload
{
    public string? StepName { get; set; }
    public string? AssignedRole { get; set; }
    public string? RejectReason { get; set; }
    public string? TargetStepName { get; set; }
    public string? TargetRole { get; set; }
}
