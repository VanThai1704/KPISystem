using System.Text.Json;
using AuthSample.Api.Data;
using AuthSample.Api.Dtos;
using AuthSample.Api.Models;

namespace AuthSample.Api.Services;

internal static class EvaluationAuditHelper
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static void AddLog(
        ApplicationDbContext db,
        int evaluationId,
        int actorId,
        string action,
        EvaluationAuditPayload? payload = null)
    {
        db.AuditLogs.Add(new AuditLog
        {
            EvaluationId = evaluationId,
            ActorId = actorId,
            Action = action,
            AfterData = payload == null ? null : JsonSerializer.Serialize(payload, JsonOptions),
            CreatedAt = DateTime.UtcNow
        });
    }

    public static List<EvaluationActionHistoryDto> BuildTimeline(IEnumerable<AuditLog> logs)
    {
        var list = new List<EvaluationActionHistoryDto>();
        foreach (var log in logs.OrderBy(l => l.CreatedAt))
        {
            var payload = DeserializePayload(log.AfterData);
            var role = payload?.AssignedRole ?? string.Empty;

            list.Add(new EvaluationActionHistoryDto
            {
                OccurredAt = log.CreatedAt,
                ActorName = log.Actor?.FullName ?? "—",
                ActorCode = log.Actor?.EmployeeCode,
                ActionType = log.Action,
                ActionLabel = EvaluationDisplayHelper.ResolveAuditActionLabel(log.Action, role, payload),
                StepName = payload?.StepName,
                RoleLabel = EvaluationDisplayHelper.RoleLabel(role),
                TargetStepName = payload?.TargetStepName,
                Detail = log.Action == EvaluationAuditActions.StepRejected ? payload?.RejectReason : null
            });
        }

        return list;
    }

    public static List<EvaluationActionHistoryDto> BuildMergedTimeline(
        IEnumerable<AuditLog> logs,
        Evaluation evaluation,
        IReadOnlyDictionary<string, User> approvers)
    {
        var auditActions = BuildTimeline(logs);
        var fallbackActions = BuildFallbackTimeline(evaluation, approvers, auditActions);

        if (auditActions.Count == 0)
            return fallbackActions;

        if (fallbackActions.Count == 0)
            return auditActions;

        var merged = new List<EvaluationActionHistoryDto>(auditActions);
        merged.AddRange(fallbackActions);
        return merged
            .OrderBy(a => a.OccurredAt)
            .ThenBy(a => ActionSortOrder(a.ActionType))
            .ToList();
    }

    private static int ActionSortOrder(string actionType) => actionType switch
    {
        EvaluationAuditActions.EvaluationCreated => 0,
        EvaluationAuditActions.StepSubmitted => 1,
        EvaluationAuditActions.StepRejected => 2,
        EvaluationAuditActions.EvaluationCompleted => 3,
        _ => 9
    };

    public static List<EvaluationActionHistoryDto> BuildFallbackTimeline(
        Evaluation evaluation,
        IReadOnlyDictionary<string, User> approvers,
        IReadOnlyList<EvaluationActionHistoryDto>? existingAuditActions = null)
    {
        existingAuditActions ??= Array.Empty<EvaluationActionHistoryDto>();
        var hasAuditRejects = existingAuditActions.Any(a =>
            a.ActionType == EvaluationAuditActions.StepRejected);

        var supplemental = new List<EvaluationActionHistoryDto>();

        if (!existingAuditActions.Any(a => a.ActionType == EvaluationAuditActions.EvaluationCreated))
        {
            supplemental.Add(new EvaluationActionHistoryDto
            {
                OccurredAt = evaluation.CreatedAt,
                ActorName = evaluation.Evaluatee.FullName,
                ActorCode = evaluation.Evaluatee.EmployeeCode,
                ActionType = EvaluationAuditActions.EvaluationCreated,
                ActionLabel = EvaluationDisplayHelper.ResolveAuditActionLabel(
                    EvaluationAuditActions.EvaluationCreated, RoleConstants.Employee, null),
                RoleLabel = EvaluationDisplayHelper.RoleLabel(RoleConstants.Employee)
            });
        }

        foreach (var step in EvaluationWorkflowHelper.OrderSteps(evaluation.Steps))
        {
            var role = step.WorkflowStep?.AssignedRole ?? string.Empty;
            var (name, code) = EvaluationDisplayHelper.ResolveAssigneeDisplay(step, approvers);

            if (step.CompletedAt.HasValue
                && EvaluationWorkflowHelper.IsCompletedStatus(step.Status)
                && !HasMatchingAuditSubmit(existingAuditActions, step.StepName, step.CompletedAt.Value))
            {
                supplemental.Add(new EvaluationActionHistoryDto
                {
                    OccurredAt = step.CompletedAt.Value,
                    ActorName = name,
                    ActorCode = code,
                    ActionType = EvaluationAuditActions.StepSubmitted,
                    ActionLabel = EvaluationDisplayHelper.ResolveAuditActionLabel(
                        EvaluationAuditActions.StepSubmitted, role, null),
                    StepName = step.StepName,
                    RoleLabel = EvaluationDisplayHelper.RoleLabel(role)
                });
            }

            if (!hasAuditRejects
                && !string.IsNullOrWhiteSpace(step.RejectReason)
                && step.CompletedAt.HasValue
                && EvaluationWorkflowHelper.IsRejectedStatus(step.Status))
            {
                supplemental.Add(new EvaluationActionHistoryDto
                {
                    OccurredAt = step.CompletedAt.Value,
                    ActorName = name,
                    ActorCode = code,
                    ActionType = EvaluationAuditActions.StepRejected,
                    ActionLabel = EvaluationDisplayHelper.ResolveAuditActionLabel(
                        EvaluationAuditActions.StepRejected, role, null),
                    StepName = step.StepName,
                    RoleLabel = EvaluationDisplayHelper.RoleLabel(role),
                    Detail = step.RejectReason
                });
            }
        }

        if (evaluation.CompletedAt.HasValue
            && evaluation.Status == EvaluationStatusConstants.Completed
            && !existingAuditActions.Any(a => a.ActionType == EvaluationAuditActions.EvaluationCompleted))
        {
            var smStep = EvaluationWorkflowHelper.GetStepByRole(evaluation.Steps, RoleConstants.SeniorManager);
            var (name, code) = smStep != null
                ? EvaluationDisplayHelper.ResolveAssigneeDisplay(smStep, approvers)
                : (EvaluationDisplayHelper.RoleLabel(RoleConstants.SeniorManager), null);

            supplemental.Add(new EvaluationActionHistoryDto
            {
                OccurredAt = evaluation.CompletedAt.Value,
                ActorName = name,
                ActorCode = code,
                ActionType = EvaluationAuditActions.EvaluationCompleted,
                ActionLabel = EvaluationDisplayHelper.ResolveAuditActionLabel(
                    EvaluationAuditActions.EvaluationCompleted, RoleConstants.SeniorManager, null),
                StepName = smStep?.StepName,
                RoleLabel = EvaluationDisplayHelper.RoleLabel(RoleConstants.SeniorManager)
            });
        }

        return supplemental;
    }

    private static bool HasMatchingAuditSubmit(
        IReadOnlyList<EvaluationActionHistoryDto> auditActions,
        string? stepName,
        DateTime completedAt)
    {
        if (string.IsNullOrWhiteSpace(stepName))
            return false;

        return auditActions.Any(a =>
            a.ActionType == EvaluationAuditActions.StepSubmitted
            && string.Equals(a.StepName, stepName, StringComparison.OrdinalIgnoreCase)
            && Math.Abs((a.OccurredAt - completedAt).TotalMinutes) < 3);
    }

    private static EvaluationAuditPayload? DeserializePayload(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            return JsonSerializer.Deserialize<EvaluationAuditPayload>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }
}
