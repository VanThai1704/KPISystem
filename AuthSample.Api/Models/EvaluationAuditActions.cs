namespace AuthSample.Api.Models;

/// <summary>Mã hành động ghi vào AuditLogs.</summary>
public static class EvaluationAuditActions
{
    public const string EvaluationCreated = "evaluation.created";
    public const string StepSubmitted = "step.submitted";
    public const string StepRejected = "step.rejected";
    public const string EvaluationCompleted = "evaluation.completed";
}
