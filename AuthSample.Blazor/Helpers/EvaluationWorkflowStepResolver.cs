using AuthSample.Blazor.Auth;
using AuthSample.Blazor.Models;

namespace AuthSample.Blazor.Helpers;

internal static class EvaluationWorkflowStepResolver
{
    public static bool StatusEquals(string? status, string expected) =>
        string.Equals(status?.Trim(), expected, StringComparison.OrdinalIgnoreCase);

    public static bool IsCompletedStatus(string? status) =>
        StatusEquals(status, EvaluationStatusConstants.Completed);

    public static bool IsRejectedStatus(string? status) =>
        StatusEquals(status, EvaluationStatusConstants.Rejected);

    public static bool IsActionableStatus(string? status) =>
        StatusEquals(status, EvaluationStatusConstants.Pending)
        || StatusEquals(status, EvaluationStatusConstants.InProgress);

    public static bool IsQlttRole(string? role) =>
        string.Equals(role, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase);

    public static bool IsHrRole(string? role) =>
        string.Equals(role, RoleConstants.HR, StringComparison.OrdinalIgnoreCase);

    public static bool IsSeniorManagerRole(string? role) =>
        string.Equals(role, RoleConstants.SeniorManager, StringComparison.OrdinalIgnoreCase);

    public static EvaluationStepDto? GetCurrentActiveStep(EvaluationDto evaluation) =>
        GetCurrentActiveStep(evaluation.Steps);

    public static EvaluationStepDto? GetCurrentActiveStep(IEnumerable<EvaluationStepDto> steps) =>
        steps.OrderBy(s => s.StepOrder).FirstOrDefault(s => !IsCompletedStatus(s.Status));

    public static EvaluationStepDto? GetCurrentActionableStep(EvaluationDto evaluation) =>
        GetCurrentActionableStep(evaluation.Steps);

    public static EvaluationStepDto? GetEffectiveActionStep(EvaluationDto evaluation) =>
        GetCurrentActionableStep(evaluation) ?? GetCurrentActiveStep(evaluation);

    public static EvaluationStepDto? GetCurrentActionableStep(IEnumerable<EvaluationStepDto> steps) =>
        steps.OrderBy(s => s.StepOrder).FirstOrDefault(s => IsActionableStatus(s.Status));

    public static bool IsEmployeeStepCompleted(EvaluationDto evaluation)
    {
        var hasEmployeeStep = evaluation.Steps.Any(s =>
            string.Equals(s.AssignedRole, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase));
        if (!hasEmployeeStep)
            return true;

        return evaluation.Steps.Any(s =>
            string.Equals(s.AssignedRole, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase)
            && IsCompletedStatus(s.Status));
    }

    public static bool IsQlttStepCompleted(EvaluationDto evaluation) =>
        evaluation.Steps.Any(s => IsQlttRole(s.AssignedRole) && IsCompletedStatus(s.Status));

    public static bool StepStillNeedsScoring(EvaluationStepDto step) =>
        !IsCompletedStatus(step.Status) && !IsRejectedStatus(step.Status);

    public static bool StepNeedsActorWork(EvaluationStepDto step) =>
        StepStillNeedsScoring(step) || IsRejectedStatus(step.Status);

    public static bool IsDualHrQlttEditWindow(EvaluationDto evaluation) =>
        IsDualRoleWindow(
            evaluation,
            IsEmployeeStepCompleted,
            GetQlttStep,
            GetHrStep);

    public static bool IsDualHrQlttScoreWindow(EvaluationDto evaluation) =>
        IsDualRoleWindow(
            evaluation,
            IsEmployeeStepCompleted,
            GetQlttStep,
            GetHrStep,
            requireBoth: true);

    public static bool IsDualHrSmEditWindow(EvaluationDto evaluation) =>
        IsDualRoleWindow(
            evaluation,
            IsQlttStepCompleted,
            GetHrStep,
            GetSeniorManagerStep);

    public static bool IsDualHrSmScoreWindow(EvaluationDto evaluation) =>
        IsDualRoleWindow(
            evaluation,
            IsQlttStepCompleted,
            GetHrStep,
            GetSeniorManagerStep,
            requireBoth: true);

    public static bool IsParallelHrQlttWindow(EvaluationDto evaluation) =>
        evaluation.AllowDualHrQlttScoring
        || (evaluation.CanScoreAsMiddleManager
            && evaluation.CanScoreAsHr
            && IsDualHrQlttEditWindow(evaluation));

    public static bool IsParallelHrSmWindow(EvaluationDto evaluation) =>
        evaluation.AllowDualHrSmScoring
        || (evaluation.CanScoreAsHr
            && evaluation.CanScoreAsSeniorManager
            && IsDualHrSmEditWindow(evaluation));

    /// <summary>Phiếu QL cấp trung (không có bước HR): NS đã nộp, QLTT hoặc QLCC còn việc.</summary>
    public static bool IsDualQlttQlccEditWindow(EvaluationDto evaluation)
    {
        if (GetHrStep(evaluation) != null)
            return false;

        var qltt = GetQlttStep(evaluation);
        var sm = GetSeniorManagerStep(evaluation);
        if (qltt == null || sm == null)
            return false;

        if (!IsEmployeeStepCompleted(evaluation))
            return false;

        return StepNeedsActorWork(qltt) || StepNeedsActorWork(sm);
    }

    /// <summary>User vừa QLTT vừa QLCC trên phiếu QL cấp trung — chấm + duyệt song song.</summary>
    public static bool IsParallelQlttQlccWindow(EvaluationDto evaluation) =>
        evaluation.AllowDualQlttQlccScoring
        || (evaluation.CanScoreAsMiddleManager
            && evaluation.CanScoreAsSeniorManager
            && IsDualQlttQlccEditWindow(evaluation));

    public static EvaluationStepDto? GetQlttStep(EvaluationDto evaluation) =>
        evaluation.Steps.FirstOrDefault(s => IsQlttRole(s.AssignedRole));

    public static EvaluationStepDto? GetHrStep(EvaluationDto evaluation) =>
        evaluation.Steps.FirstOrDefault(s => IsHrRole(s.AssignedRole));

    public static EvaluationStepDto? GetSeniorManagerStep(EvaluationDto evaluation) =>
        evaluation.Steps.FirstOrDefault(s => IsSeniorManagerRole(s.AssignedRole));

    /// <summary>Phiếu QL cấp trung (mẫu TargetRole = MiddleManager).</summary>
    public static bool IsMiddleManagerPipeline(EvaluationDto evaluation) =>
        EvaluationFormLabels.IsQlCapTrungForm(evaluation.TemplateTargetRole);

    /// <summary>NS được đánh giá đang nháp hoặc bước tự kê khai (mẫu NV và QL cấp trung).</summary>
    public static bool IsEvaluateeSelfDeclarePhase(EvaluationDto evaluation, int userId)
    {
        if (evaluation.EvaluateeId != userId)
            return false;

        if (StatusEquals(evaluation.Status, EvaluationStatusConstants.Draft))
            return true;

        return string.Equals(
            GetEffectiveActionStep(evaluation)?.AssignedRole,
            RoleConstants.Employee,
            StringComparison.OrdinalIgnoreCase);
    }

    public static IReadOnlyList<EvaluationStepDto> GetVisuallyActiveSteps(EvaluationDto evaluation)
    {
        if (IsParallelHrQlttWindow(evaluation))
        {
            return evaluation.Steps
                .Where(s => (IsQlttRole(s.AssignedRole) || IsHrRole(s.AssignedRole))
                            && StepNeedsActorWork(s))
                .OrderBy(s => s.StepOrder)
                .ToList();
        }

        if (IsParallelHrSmWindow(evaluation))
        {
            return evaluation.Steps
                .Where(s => (IsHrRole(s.AssignedRole) || IsSeniorManagerRole(s.AssignedRole))
                            && StepNeedsActorWork(s))
                .OrderBy(s => s.StepOrder)
                .ToList();
        }

        if (IsParallelQlttQlccWindow(evaluation))
        {
            return evaluation.Steps
                .Where(s => (IsQlttRole(s.AssignedRole) || IsSeniorManagerRole(s.AssignedRole))
                            && StepNeedsActorWork(s))
                .OrderBy(s => s.StepOrder)
                .ToList();
        }

        var single = GetCurrentActionableStep(evaluation) ?? GetCurrentActiveStep(evaluation);
        return single != null ? new[] { single } : Array.Empty<EvaluationStepDto>();
    }

    public static bool IsStepVisuallyActive(EvaluationStepDto step, EvaluationDto evaluation) =>
        GetVisuallyActiveSteps(evaluation).Any(s => s.Id == step.Id);

    private static bool IsDualRoleWindow(
        EvaluationDto evaluation,
        Func<EvaluationDto, bool> priorStepDone,
        Func<EvaluationDto, EvaluationStepDto?> getFirstStep,
        Func<EvaluationDto, EvaluationStepDto?> getSecondStep,
        bool requireBoth = false)
    {
        if (!priorStepDone(evaluation))
            return false;

        var first = getFirstStep(evaluation);
        var second = getSecondStep(evaluation);
        if (first == null || second == null)
            return false;

        return requireBoth
            ? StepNeedsActorWork(first) && StepNeedsActorWork(second)
            : StepNeedsActorWork(first) || StepNeedsActorWork(second);
    }
}
