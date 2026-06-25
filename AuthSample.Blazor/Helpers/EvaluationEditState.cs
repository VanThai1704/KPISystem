using AuthSample.Blazor.Auth;
using AuthSample.Blazor.Models;

namespace AuthSample.Blazor.Helpers;

/// <summary>Trạng thái quyền sửa phiếu — tính một lần mỗi lần Refresh.</summary>
internal sealed class EvaluationEditState
{
    private readonly EvaluationDto _evaluation;
    private readonly KpiUserRoles _roles;

    public string ActiveStepRole { get; }
    public bool ActiveStepCanReject { get; }
    public bool IsAdminViewOnly { get; }
    public bool IsStepCompleted { get; }
    public bool HasCompletedMyStep { get; }
    public bool IsNotMyTurnYet { get; }

    public bool IsParallelHrQlttWindow { get; }
    public bool IsParallelHrSmWindow { get; }
    public bool IsParallelQlttQlccWindow { get; }
    public bool IsDualHrQlttScoreWindow { get; }
    public bool IsDualHrSmScoreWindow { get; }
    public bool IsMiddleManagerPipeline { get; }
    public bool IsEvaluateeSelfDeclarePhase { get; }
    public bool IsSeniorManagerStep { get; }
    public bool UsesSeniorManagerActionBar { get; }

    private EvaluationEditState(
        EvaluationDto evaluation,
        KpiUserRoles roles,
        string activeStepRole,
        bool activeStepCanReject,
        bool isAdminViewOnly,
        bool isStepCompleted,
        bool hasCompletedMyStep,
        bool isNotMyTurnYet)
    {
        _evaluation = evaluation;
        _roles = roles;
        ActiveStepRole = activeStepRole;
        ActiveStepCanReject = activeStepCanReject;
        IsAdminViewOnly = isAdminViewOnly;
        IsStepCompleted = isStepCompleted;
        HasCompletedMyStep = hasCompletedMyStep;
        IsNotMyTurnYet = isNotMyTurnYet;

        IsParallelHrQlttWindow = EvaluationWorkflowStepResolver.IsParallelHrQlttWindow(evaluation);
        IsParallelHrSmWindow = EvaluationWorkflowStepResolver.IsParallelHrSmWindow(evaluation);
        IsParallelQlttQlccWindow = EvaluationWorkflowStepResolver.IsParallelQlttQlccWindow(evaluation);
        IsDualHrQlttScoreWindow = EvaluationWorkflowStepResolver.IsDualHrQlttScoreWindow(evaluation);
        IsDualHrSmScoreWindow = EvaluationWorkflowStepResolver.IsDualHrSmScoreWindow(evaluation);
        IsMiddleManagerPipeline = EvaluationWorkflowStepResolver.IsMiddleManagerPipeline(evaluation);
        IsEvaluateeSelfDeclarePhase =
            EvaluationWorkflowStepResolver.IsEvaluateeSelfDeclarePhase(evaluation, roles.UserId);
        IsSeniorManagerStep = string.Equals(activeStepRole, RoleConstants.SeniorManager, StringComparison.OrdinalIgnoreCase)
                              && !IsParallelHrSmWindow;
        // QLTT+QLCC: nộp 1 lần là chấm QLTT + duyệt QLCC, dùng thanh hành động "Phê duyệt & hoàn tất".
        UsesSeniorManagerActionBar = IsSeniorManagerStep || IsParallelHrSmWindow || IsParallelQlttQlccWindow;
    }

    public static EvaluationEditState Create(EvaluationDto evaluation, KpiUserRoles roles)
    {
        var (activeStepRole, canReject) = ResolveActiveStepMeta(evaluation);
        var isAdmin = roles.IsAdminOnly;
        var (isStepCompleted, hasFinished, notYet) = ComputeTurnFlags(evaluation, roles, activeStepRole, isAdmin);

        return new EvaluationEditState(
            evaluation,
            roles,
            activeStepRole,
            canReject,
            isAdmin,
            isStepCompleted,
            hasFinished,
            notYet);
    }

    private static (string Role, bool CanReject) ResolveActiveStepMeta(EvaluationDto evaluation)
    {
        if (EvaluationWorkflowStepResolver.IsParallelHrQlttWindow(evaluation))
        {
            var qltt = EvaluationWorkflowStepResolver.GetQlttStep(evaluation);
            return (qltt?.AssignedRole ?? string.Empty, qltt?.CanReject ?? false);
        }

        if (EvaluationWorkflowStepResolver.IsParallelHrSmWindow(evaluation))
        {
            var hr = EvaluationWorkflowStepResolver.GetHrStep(evaluation);
            return (hr?.AssignedRole ?? RoleConstants.HR, hr?.CanReject ?? false);
        }

        var step = EvaluationWorkflowStepResolver.GetEffectiveActionStep(evaluation);
        return (step?.AssignedRole ?? string.Empty, step?.CanReject ?? false);
    }

    private static (bool IsStepCompleted, bool HasFinishedMyStep, bool IsNotMyTurnYet) ComputeTurnFlags(
        EvaluationDto evaluation,
        KpiUserRoles roles,
        string activeStepRole,
        bool isAdmin)
    {
        if (isAdmin)
            return (true, false, false);

        if (evaluation.Status == EvaluationStatusConstants.Completed)
            return (true, false, false);

        var parallel = EvaluationWorkflowStepResolver.IsParallelHrQlttWindow(evaluation)
                       || EvaluationWorkflowStepResolver.IsParallelHrSmWindow(evaluation);

        if (parallel)
        {
            var finished = HasFinishedAllAssignedSteps(evaluation, roles);
            return (false, finished, false);
        }

        var isMyTurn = IsUsersTurnForRole(evaluation, roles, activeStepRole, activeStepRole);
        var hasFinished = !isMyTurn && HasFinishedAllAssignedSteps(evaluation, roles);
        return (!isMyTurn, hasFinished, !isMyTurn && !hasFinished);
    }

    public IReadOnlyList<string> GetValidationRoles()
    {
        if (IsParallelHrQlttWindow)
        {
            return Collect(
                (RoleConstants.MiddleManager, CanEditColumn2(RoleConstants.MiddleManager)),
                (RoleConstants.HR, CanEditColumn2(RoleConstants.HR)));
        }

        if (IsParallelHrSmWindow)
        {
            return Collect(
                (RoleConstants.HR, CanEditColumn2(RoleConstants.HR)),
                (RoleConstants.SeniorManager, CanEditFreeTextField(RoleConstants.SeniorManager)));
        }

        return string.IsNullOrEmpty(ActiveStepRole)
            ? Array.Empty<string>()
            : new[] { ActiveStepRole };
    }

    public bool CanEditSelfScore() => !IsAdminViewOnly && IsEvaluateeSelfDeclarePhase;

    public bool CanEditFreeTextField(string assignedRole)
    {
        if (IsAdminViewOnly)
            return false;

        if (string.Equals(assignedRole, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase))
            return IsEvaluateeSelfDeclarePhase;

        if (EvaluationWorkflowStepResolver.IsQlttRole(assignedRole)
            || EvaluationWorkflowStepResolver.IsHrRole(assignedRole))
            return CanEditColumn2(assignedRole);

        if (EvaluationWorkflowStepResolver.IsSeniorManagerRole(assignedRole))
        {
            if (IsParallelHrSmWindow)
                return StepStillEditable(RoleConstants.SeniorManager)
                       && (_evaluation.CanScoreAsSeniorManager || _roles.IsSeniorManager);

            return _roles.IsSeniorManager
                   && string.Equals(ActiveStepRole, RoleConstants.SeniorManager, StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    public bool CanEditColumn2(string evaluatedBy)
    {
        if (IsAdminViewOnly)
            return false;

        if (!EvaluationWorkflowStepResolver.IsEmployeeStepCompleted(_evaluation))
            return false;

        if (EvaluationWorkflowStepResolver.IsQlttRole(evaluatedBy))
        {
            var hasMiddleManagerStep = _evaluation.Steps.Any(s =>
                string.Equals(s.AssignedRole, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase));

            if (!hasMiddleManagerStep)
            {
                return _evaluation.CanScoreAsSeniorManager
                       && string.Equals(ActiveStepRole, RoleConstants.SeniorManager, StringComparison.OrdinalIgnoreCase);
            }

            return _evaluation.CanScoreAsMiddleManager
                   && (IsParallelHrQlttWindow
                       || string.Equals(ActiveStepRole, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase))
                   && StepStillEditable(RoleConstants.MiddleManager);
        }

        if (EvaluationWorkflowStepResolver.IsHrRole(evaluatedBy))
        {
            if (IsParallelHrSmWindow)
                return _evaluation.CanScoreAsHr && StepStillEditable(RoleConstants.HR);

            return _evaluation.CanScoreAsHr
                   && (IsParallelHrQlttWindow
                       || string.Equals(ActiveStepRole, RoleConstants.HR, StringComparison.OrdinalIgnoreCase))
                   && StepStillEditable(RoleConstants.HR);
        }

        return false;
    }

    public bool CanSubmit(EvaluationDto evaluation)
    {
        if (IsAdminViewOnly)
            return false;

        if (evaluation.Status != EvaluationStatusConstants.Draft
            && evaluation.Status != EvaluationStatusConstants.InProgress)
            return false;

        if (IsParallelHrQlttWindow || IsParallelHrSmWindow)
            return GetValidationRoles().Count > 0;

        if (string.IsNullOrEmpty(ActiveStepRole))
            return false;

        return (ActiveStepRole == RoleConstants.Employee && IsEvaluateeSelfDeclarePhase)
               || (ActiveStepRole == RoleConstants.MiddleManager && _evaluation.CanScoreAsMiddleManager)
               || (ActiveStepRole == RoleConstants.HR && _evaluation.CanScoreAsHr)
               || (ActiveStepRole == RoleConstants.SeniorManager && _evaluation.CanScoreAsSeniorManager);
    }

    private bool StepStillEditable(string role)
    {
        var step = _evaluation.Steps.FirstOrDefault(s =>
            string.Equals(s.AssignedRole, role, StringComparison.OrdinalIgnoreCase));
        if (step == null)
            return false;

        if (IsParallelHrQlttWindow
            && EvaluationWorkflowStepResolver.IsRejectedStatus(step.Status)
            && (EvaluationWorkflowStepResolver.IsQlttRole(role) || EvaluationWorkflowStepResolver.IsHrRole(role)))
            return EvaluationWorkflowStepResolver.IsEmployeeStepCompleted(_evaluation);

        if (IsParallelHrSmWindow
            && EvaluationWorkflowStepResolver.IsRejectedStatus(step.Status)
            && (EvaluationWorkflowStepResolver.IsHrRole(role)
                || EvaluationWorkflowStepResolver.IsSeniorManagerRole(role)))
            return EvaluationWorkflowStepResolver.IsQlttStepCompleted(_evaluation);

        return EvaluationWorkflowStepResolver.StepStillNeedsScoring(step);
    }

    private static bool IsUsersTurnForRole(
        EvaluationDto evaluation,
        KpiUserRoles roles,
        string activeStepRole,
        string roleToCheck)
    {
        var parallel = EvaluationWorkflowStepResolver.IsParallelHrQlttWindow(evaluation)
                       || EvaluationWorkflowStepResolver.IsParallelHrSmWindow(evaluation);

        if (parallel)
        {
            if (EvaluationWorkflowStepResolver.IsQlttRole(roleToCheck))
                return evaluation.CanScoreAsMiddleManager
                       && StepStillEditableStatic(evaluation, RoleConstants.MiddleManager);
            if (EvaluationWorkflowStepResolver.IsHrRole(roleToCheck))
                return evaluation.CanScoreAsHr
                       && StepStillEditableStatic(evaluation, RoleConstants.HR);
            if (EvaluationWorkflowStepResolver.IsSeniorManagerRole(roleToCheck))
                return evaluation.CanScoreAsSeniorManager
                       && StepStillEditableStatic(evaluation, RoleConstants.SeniorManager);
            return false;
        }

        if (!string.Equals(roleToCheck, activeStepRole, StringComparison.OrdinalIgnoreCase))
            return false;

        if (string.Equals(roleToCheck, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase))
            return EvaluationWorkflowStepResolver.IsEvaluateeSelfDeclarePhase(evaluation, roles.UserId);

        if (EvaluationWorkflowStepResolver.IsQlttRole(roleToCheck))
            return evaluation.CanScoreAsMiddleManager;

        if (EvaluationWorkflowStepResolver.IsHrRole(roleToCheck))
            return evaluation.CanScoreAsHr;

        if (EvaluationWorkflowStepResolver.IsSeniorManagerRole(roleToCheck))
            return evaluation.CanScoreAsSeniorManager;

        return false;
    }

    private static bool StepStillEditableStatic(EvaluationDto evaluation, string role)
    {
        var step = evaluation.Steps.FirstOrDefault(s =>
            string.Equals(s.AssignedRole, role, StringComparison.OrdinalIgnoreCase));
        if (step == null)
            return false;

        var parallelQltt = EvaluationWorkflowStepResolver.IsParallelHrQlttWindow(evaluation);
        var parallelSm = EvaluationWorkflowStepResolver.IsParallelHrSmWindow(evaluation);

        if (parallelQltt
            && EvaluationWorkflowStepResolver.IsRejectedStatus(step.Status)
            && (EvaluationWorkflowStepResolver.IsQlttRole(role) || EvaluationWorkflowStepResolver.IsHrRole(role)))
            return EvaluationWorkflowStepResolver.IsEmployeeStepCompleted(evaluation);

        if (parallelSm
            && EvaluationWorkflowStepResolver.IsRejectedStatus(step.Status)
            && (EvaluationWorkflowStepResolver.IsHrRole(role)
                || EvaluationWorkflowStepResolver.IsSeniorManagerRole(role)))
            return EvaluationWorkflowStepResolver.IsQlttStepCompleted(evaluation);

        return EvaluationWorkflowStepResolver.StepStillNeedsScoring(step);
    }

    private static bool HasFinishedAllAssignedSteps(EvaluationDto evaluation, KpiUserRoles roles)
    {
        var activeRole = ResolveActiveStepMeta(evaluation).Role;
        return evaluation.Steps
            .Where(s => IsUsersTurnForRole(evaluation, roles, activeRole, s.AssignedRole))
            .All(s => EvaluationWorkflowStepResolver.IsCompletedStatus(s.Status)
                      || EvaluationWorkflowStepResolver.IsRejectedStatus(s.Status));
    }

    private static IReadOnlyList<string> Collect(params (string Role, bool CanEdit)[] entries)
    {
        var roles = new List<string>(entries.Length);
        foreach (var (role, canEdit) in entries)
        {
            if (canEdit)
                roles.Add(role);
        }

        return roles;
    }
}
