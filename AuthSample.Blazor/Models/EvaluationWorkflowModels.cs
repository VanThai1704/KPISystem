namespace AuthSample.Blazor.Models;

public sealed class EvaluationWorkflowDto
{
    public int EvaluationId { get; set; }
    public string EvaluateeName { get; set; } = string.Empty;
    public string? EvaluateeCode { get; set; }
    public string PeriodName { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public string EvaluationStatus { get; set; } = string.Empty;
    public string EvaluationStatusLabel { get; set; } = string.Empty;
    public EvaluationCurrentStepDto? CurrentStep { get; set; }
    public List<EvaluationActionHistoryDto> Actions { get; set; } = new();
}

public sealed class EvaluationActionHistoryDto
{
    public DateTime OccurredAt { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string? ActorCode { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string ActionLabel { get; set; } = string.Empty;
    public string? StepName { get; set; }
    public string? RoleLabel { get; set; }
    public string? TargetStepName { get; set; }
    public string? Detail { get; set; }
}

public sealed class EvaluationCurrentStepDto
{
    public string StepName { get; set; } = string.Empty;
    public string AssignedRole { get; set; } = string.Empty;
    public string AssignedRoleLabel { get; set; } = string.Empty;
    public string AssigneeName { get; set; } = string.Empty;
    public string? AssigneeCode { get; set; }
    public string Status { get; set; } = string.Empty;
    public string StatusLabel { get; set; } = string.Empty;
}
