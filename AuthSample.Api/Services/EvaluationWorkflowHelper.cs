using AuthSample.Api.Data;
using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Services;

internal static class EvaluationWorkflowHelper
{
    public static int GetStepOrder(EvaluationStep step) =>
        step.WorkflowStep?.StepOrder ?? step.StepOrder;

    public static List<EvaluationStep> OrderSteps(IEnumerable<EvaluationStep> steps) =>
        steps.OrderBy(GetStepOrder).ToList();

    /// <summary>
    /// Bước đang chờ xử lý — bước chưa Completed đầu tiên theo thứ tự (kể cả Rejected sau trả về).
    /// </summary>
    public static EvaluationStep? GetCurrentActiveStep(IEnumerable<EvaluationStep> steps) =>
        GetCurrentActiveStepCore(OrderSteps(steps));

    private static EvaluationStep? GetCurrentActiveStepCore(IReadOnlyList<EvaluationStep> ordered) =>
        ordered.FirstOrDefault(s => !IsCompletedStatus(s.Status));

    /// <summary>
    /// Bước cần ai đó thao tác ngay (Pending/InProgress). Bỏ qua Rejected — sau khi trả về, lượt thuộc bước trước.
    /// </summary>
    public static EvaluationStep? GetCurrentActionableStep(IEnumerable<EvaluationStep> steps) =>
        GetCurrentActionableStepCore(OrderSteps(steps));

    private static EvaluationStep? GetCurrentActionableStepCore(IReadOnlyList<EvaluationStep> ordered) =>
        ordered.FirstOrDefault(s => IsActionableStatus(s.Status));

    public static bool StatusEquals(string? status, string expected) =>
        string.Equals(status?.Trim(), expected, StringComparison.OrdinalIgnoreCase);

    public static bool IsCompletedStatus(string? status) =>
        StatusEquals(status, EvaluationStatusConstants.Completed);

    public static bool IsRejectedStatus(string? status) =>
        StatusEquals(status, EvaluationStatusConstants.Rejected);

    public static bool IsActionableStatus(string? status) =>
        StatusEquals(status, EvaluationStatusConstants.Pending)
        || StatusEquals(status, EvaluationStatusConstants.InProgress);

    public static bool HasActorFinishedStep(EvaluationStep step, string assignedRole) =>
        string.Equals(step.WorkflowStep?.AssignedRole, assignedRole, StringComparison.OrdinalIgnoreCase)
        && (IsCompletedStatus(step.Status) || IsRejectedStatus(step.Status));

    /// <summary>
    /// Phiếu đang tới lượt một trong các vai trò thao tác (dùng cho /pending).
    /// </summary>
    public static bool HasSystemRolePair(IEnumerable<string> actorRoles, string roleA, string roleB) =>
        actorRoles.Any(r => string.Equals(r, roleA, StringComparison.OrdinalIgnoreCase))
        && actorRoles.Any(r => string.Equals(r, roleB, StringComparison.OrdinalIgnoreCase));

    public static bool CanDualScoreHrAndQltt(IEnumerable<string> actorRoles) =>
        HasSystemRolePair(actorRoles, RoleConstants.HR, RoleConstants.MiddleManager);

    public static bool CanDualScoreHrAndSeniorManager(IEnumerable<string> actorRoles) =>
        HasSystemRolePair(actorRoles, RoleConstants.HR, RoleConstants.SeniorManager);

    /// <summary>User vừa là QLTT vừa là QLCC — chấm + duyệt song song trên phiếu QL cấp trung.</summary>
    public static bool CanDualScoreQlttAndQlcc(IEnumerable<string> actorRoles) =>
        HasSystemRolePair(actorRoles, RoleConstants.MiddleManager, RoleConstants.SeniorManager);

    /// <summary>
    /// Phiếu QL cấp trung: quy trình QLTT → QLCC, KHÔNG có bước HR.
    /// Dùng để giới hạn dual QLTT+QLCC, tránh ảnh hưởng phiếu Nhân viên (có bước HR).
    /// </summary>
    private static bool IsQlCapTrungPipeline(IEnumerable<EvaluationStep> steps) =>
        GetStepByRoleCore(steps, RoleConstants.HR) == null
        && GetStepByRoleCore(steps, RoleConstants.MiddleManager) != null
        && GetStepByRoleCore(steps, RoleConstants.SeniorManager) != null;

    public static bool IsRoleStepCompleted(IEnumerable<EvaluationStep> steps, string assignedRole) =>
        steps.Any(s =>
            string.Equals(s.WorkflowStep?.AssignedRole, assignedRole, StringComparison.OrdinalIgnoreCase)
            && IsCompletedStatus(s.Status));

    public static bool IsEmployeeStepCompleted(IEnumerable<EvaluationStep> steps)
    {
        var hasEmployeeStep = steps.Any(s =>
            string.Equals(s.WorkflowStep?.AssignedRole, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase));
        if (!hasEmployeeStep)
            return true;

        return steps.Any(s =>
            string.Equals(s.WorkflowStep?.AssignedRole, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase)
            && IsCompletedStatus(s.Status));
    }

    public static bool StepStillNeedsScoring(EvaluationStep step) =>
        !IsCompletedStatus(step.Status) && !IsRejectedStatus(step.Status);

    /// <summary>Bước cần người duyệt xử lý (kể cả rejected chờ mở lại sau khi NV nộp lại).</summary>
    public static bool StepNeedsActorWork(EvaluationStep step) =>
        StepStillNeedsScoring(step) || IsRejectedStatus(step.Status);

    /// <summary>
    /// NV đã nộp; còn ít nhất một bước QLTT hoặc HR chưa xong — cho phép sửa UI khi user có cả hai role.
    /// </summary>
    public static bool IsDualHrQlttEditWindow(IEnumerable<EvaluationStep> steps)
    {
        if (!IsEmployeeStepCompleted(steps))
            return false;

        var qltt = GetStepByRoleCore(steps, RoleConstants.MiddleManager);
        var hr = GetStepByRoleCore(steps, RoleConstants.HR);
        if (qltt == null || hr == null)
            return false;

        return StepNeedsActorWork(qltt) || StepNeedsActorWork(hr);
    }

    /// <summary>
    /// NV đã nộp; QLTT và HR đều chưa hoàn thành — nộp một lần hoàn tất cả hai bước.
    /// </summary>
    public static bool IsDualHrQlttScoreWindow(IEnumerable<EvaluationStep> steps)
    {
        if (!IsEmployeeStepCompleted(steps))
            return false;

        var qltt = GetStepByRoleCore(steps, RoleConstants.MiddleManager);
        var hr = GetStepByRoleCore(steps, RoleConstants.HR);
        if (qltt == null || hr == null)
            return false;

        return StepNeedsActorWork(qltt) && StepNeedsActorWork(hr);
    }

    /// <summary>
    /// QLTT đã xong; HR hoặc QLCC còn việc — user có role HR+QLCC chấm/duyệt song song.
    /// </summary>
    public static bool IsDualHrSmEditWindow(IEnumerable<EvaluationStep> steps)
    {
        if (!IsRoleStepCompleted(steps, RoleConstants.MiddleManager))
            return false;

        var hr = GetStepByRoleCore(steps, RoleConstants.HR);
        var sm = GetStepByRoleCore(steps, RoleConstants.SeniorManager);
        if (hr == null || sm == null)
            return false;

        return StepNeedsActorWork(hr) || StepNeedsActorWork(sm);
    }

    /// <summary>
    /// QLTT đã xong; HR và QLCC đều chưa hoàn thành.
    /// </summary>
    public static bool IsDualHrSmScoreWindow(IEnumerable<EvaluationStep> steps)
    {
        if (!IsRoleStepCompleted(steps, RoleConstants.MiddleManager))
            return false;

        var hr = GetStepByRoleCore(steps, RoleConstants.HR);
        var sm = GetStepByRoleCore(steps, RoleConstants.SeniorManager);
        if (hr == null || sm == null)
            return false;

        return StepNeedsActorWork(hr) && StepNeedsActorWork(sm);
    }

    /// <summary>
    /// Phiếu QL cấp trung, NS đã nộp; QLTT hoặc QLCC còn việc — user vừa QLTT vừa QLCC sửa song song.
    /// </summary>
    public static bool IsDualQlttQlccEditWindow(IEnumerable<EvaluationStep> steps)
    {
        if (!IsQlCapTrungPipeline(steps) || !IsEmployeeStepCompleted(steps))
            return false;

        var qltt = GetStepByRoleCore(steps, RoleConstants.MiddleManager);
        var sm = GetStepByRoleCore(steps, RoleConstants.SeniorManager);
        if (qltt == null || sm == null)
            return false;

        return StepNeedsActorWork(qltt) || StepNeedsActorWork(sm);
    }

    /// <summary>
    /// Phiếu QL cấp trung, NS đã nộp; QLTT và QLCC đều chưa hoàn thành — nộp một lần chấm + duyệt.
    /// </summary>
    public static bool IsDualQlttQlccScoreWindow(IEnumerable<EvaluationStep> steps)
    {
        if (!IsQlCapTrungPipeline(steps) || !IsEmployeeStepCompleted(steps))
            return false;

        var qltt = GetStepByRoleCore(steps, RoleConstants.MiddleManager);
        var sm = GetStepByRoleCore(steps, RoleConstants.SeniorManager);
        if (qltt == null || sm == null)
            return false;

        return StepNeedsActorWork(qltt) && StepNeedsActorWork(sm);
    }

    /// <summary>
    /// NV đã nộp lại nhưng bước HR/QLTT vẫn rejected (sau trả phiếu) — mở lại để chấm song song.
    /// </summary>
    public static bool TryRepairParallelHrQlttSteps(Evaluation evaluation, ApplicationDbContext db)
    {
        if (!IsEmployeeStepCompleted(evaluation.Steps) || !IsDualHrQlttEditWindow(evaluation.Steps))
            return false;

        var repaired = false;
        foreach (var role in new[] { RoleConstants.MiddleManager, RoleConstants.HR })
        {
            var step = GetStepByRoleCore(evaluation.Steps, role);
            if (step != null && IsRejectedStatus(step.Status))
            {
                ReopenReturnedStep(step, db);
                repaired = true;
            }
        }

        return repaired;
    }

    public static bool TryRepairParallelHrSmSteps(Evaluation evaluation, ApplicationDbContext db)
    {
        if (!IsRoleStepCompleted(evaluation.Steps, RoleConstants.MiddleManager)
            || !IsDualHrSmEditWindow(evaluation.Steps))
            return false;

        var repaired = false;
        foreach (var role in new[] { RoleConstants.HR, RoleConstants.SeniorManager })
        {
            var step = GetStepByRoleCore(evaluation.Steps, role);
            if (step != null && IsRejectedStatus(step.Status))
            {
                ReopenReturnedStep(step, db);
                repaired = true;
            }
        }

        return repaired;
    }

    /// <summary>Phiếu QL cấp trung: NS đã nộp lại nhưng QLTT/QLCC vẫn rejected — mở lại để chấm song song.</summary>
    public static bool TryRepairParallelQlttQlccSteps(Evaluation evaluation, ApplicationDbContext db)
    {
        if (!IsDualQlttQlccEditWindow(evaluation.Steps))
            return false;

        var repaired = false;
        foreach (var role in new[] { RoleConstants.MiddleManager, RoleConstants.SeniorManager })
        {
            var step = GetStepByRoleCore(evaluation.Steps, role);
            if (step != null && IsRejectedStatus(step.Status))
            {
                ReopenReturnedStep(step, db);
                repaired = true;
            }
        }

        return repaired;
    }

    /// <summary>
    /// Tìm step theo role — không cần sort (chỉ tìm theo role, không quan tâm thứ tự).
    /// </summary>
    public static EvaluationStep? GetStepByRole(IEnumerable<EvaluationStep> steps, string role) =>
        GetStepByRoleCore(steps, role);

    /// <summary>
    /// Tìm step theo role — scan trực tiếp, không sort (O(n) thay vì O(n log n)).
    /// </summary>
    private static EvaluationStep? GetStepByRoleCore(IEnumerable<EvaluationStep> steps, string role) =>
        steps.FirstOrDefault(s =>
            string.Equals(s.WorkflowStep?.AssignedRole, role, StringComparison.OrdinalIgnoreCase));

    public static bool TryGetDualHrQlttSteps(
        IEnumerable<EvaluationStep> steps,
        bool canScoreAsMiddleManager,
        bool canScoreAsHr,
        out EvaluationStep? qlttStep,
        out EvaluationStep? hrStep)
    {
        qlttStep = null;
        hrStep = null;

        if (!canScoreAsMiddleManager || !canScoreAsHr || !IsDualHrQlttScoreWindow(steps))
            return false;

        qlttStep = GetStepByRoleCore(steps, RoleConstants.MiddleManager);
        hrStep = GetStepByRoleCore(steps, RoleConstants.HR);
        return qlttStep != null && hrStep != null;
    }

    public static bool TryGetDualHrQlttStepsForDraft(
        IEnumerable<EvaluationStep> steps,
        bool canScoreAsMiddleManager,
        bool canScoreAsHr,
        out EvaluationStep? qlttStep,
        out EvaluationStep? hrStep)
    {
        qlttStep = null;
        hrStep = null;

        if (!canScoreAsMiddleManager || !canScoreAsHr || !IsDualHrQlttEditWindow(steps))
            return false;

        qlttStep = GetStepByRoleCore(steps, RoleConstants.MiddleManager);
        hrStep = GetStepByRoleCore(steps, RoleConstants.HR);
        return qlttStep != null && hrStep != null;
    }

    public static bool TryGetDualHrSmSteps(
        IEnumerable<EvaluationStep> steps,
        bool canScoreAsHr,
        bool canScoreAsSeniorManager,
        out EvaluationStep? hrStep,
        out EvaluationStep? smStep)
    {
        hrStep = null;
        smStep = null;

        if (!canScoreAsHr || !canScoreAsSeniorManager || !IsDualHrSmScoreWindow(steps))
            return false;

        hrStep = GetStepByRoleCore(steps, RoleConstants.HR);
        smStep = GetStepByRoleCore(steps, RoleConstants.SeniorManager);
        return hrStep != null && smStep != null;
    }

    public static bool TryGetDualHrSmStepsForDraft(
        IEnumerable<EvaluationStep> steps,
        bool canScoreAsHr,
        bool canScoreAsSeniorManager,
        out EvaluationStep? hrStep,
        out EvaluationStep? smStep)
    {
        hrStep = null;
        smStep = null;

        if (!canScoreAsHr || !canScoreAsSeniorManager || !IsDualHrSmEditWindow(steps))
            return false;

        hrStep = GetStepByRoleCore(steps, RoleConstants.HR);
        smStep = GetStepByRoleCore(steps, RoleConstants.SeniorManager);
        return hrStep != null && smStep != null;
    }

    /// <summary>Phiếu QL cấp trung: QLTT + QLCC đều chưa xong, nộp một lần chấm + duyệt.</summary>
    public static bool TryGetDualQlttQlccSteps(
        IEnumerable<EvaluationStep> steps,
        bool canScoreAsMiddleManager,
        bool canScoreAsSeniorManager,
        out EvaluationStep? qlttStep,
        out EvaluationStep? qlccStep)
    {
        qlttStep = null;
        qlccStep = null;

        if (!canScoreAsMiddleManager || !canScoreAsSeniorManager || !IsDualQlttQlccScoreWindow(steps))
            return false;

        qlttStep = GetStepByRoleCore(steps, RoleConstants.MiddleManager);
        qlccStep = GetStepByRoleCore(steps, RoleConstants.SeniorManager);
        return qlttStep != null && qlccStep != null;
    }

    public static bool TryGetDualQlttQlccStepsForDraft(
        IEnumerable<EvaluationStep> steps,
        bool canScoreAsMiddleManager,
        bool canScoreAsSeniorManager,
        out EvaluationStep? qlttStep,
        out EvaluationStep? qlccStep)
    {
        qlttStep = null;
        qlccStep = null;

        if (!canScoreAsMiddleManager || !canScoreAsSeniorManager || !IsDualQlttQlccEditWindow(steps))
            return false;

        qlttStep = GetStepByRoleCore(steps, RoleConstants.MiddleManager);
        qlccStep = GetStepByRoleCore(steps, RoleConstants.SeniorManager);
        return qlttStep != null && qlccStep != null;
    }

    /// <summary>
    /// Phiếu có đang chờ user xử lý trong /pending không.
    /// Dùng <see cref="GetCurrentActionableStep"/> (tuần tự) hoặc cửa sổ song song HR+QLTT / HR+QLCC.
    /// </summary>
    public static bool IsPendingForActor(
        IEnumerable<EvaluationStep> steps,
        EvaluationActorCapabilities actor,
        IEnumerable<string> actorRoles,
        int evaluateeId = 0,
        int actorUserId = 0)
    {
        if (actor.IsParallelHrQlttWindow)
            return true;

        if (actor.IsParallelHrSmWindow)
        {
            var hr = GetStepByRoleCore(steps, RoleConstants.HR);
            if (actor.CanActAsHr && hr != null && StepNeedsActorWork(hr))
                return true;

            var sm = GetStepByRoleCore(steps, RoleConstants.SeniorManager);
            if (actor.CanActAsSeniorManager && sm != null && StepNeedsActorWork(sm))
                return true;

            return false;
        }

        var actionable = GetCurrentActionableStep(steps);
        if (actionable == null || !StepNeedsActorWork(actionable))
            return false;

        var actionableRole = actionable.WorkflowStep?.AssignedRole ?? string.Empty;

        if (string.Equals(actionableRole, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase))
            return actor.CanActAsMiddleManager;

        if (string.Equals(actionableRole, RoleConstants.HR, StringComparison.OrdinalIgnoreCase))
            return actor.CanActAsHr;

        if (string.Equals(actionableRole, RoleConstants.SeniorManager, StringComparison.OrdinalIgnoreCase))
            return actor.CanActAsSeniorManager;

        if (string.Equals(actionableRole, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase))
        {
            // Phiếu QL cấp trung: NS được đánh giá thường chỉ có role MiddleManager, không có Employee.
            if (actorUserId > 0 && evaluateeId == actorUserId)
                return true;

            return actorRoles.Any(r => string.Equals(r, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase));
        }

        return actorRoles.Any(r => string.Equals(r, actionableRole, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// User có nhiều role (vd. HR + QLTT) — chỉ coi là xong khi mọi bước thuộc các role đó đã Completed/Rejected.
    /// </summary>
    public static bool HasFinishedAllActorSteps(IEnumerable<EvaluationStep> steps, IEnumerable<string> actorRoles) =>
        steps
            .Where(s => s.WorkflowStep != null && actorRoles.Contains(s.WorkflowStep.AssignedRole))
            .All(s => IsCompletedStatus(s.Status) || IsRejectedStatus(s.Status));

    public static EvaluationStep? GetEffectiveActionStep(IEnumerable<EvaluationStep> steps)
    {
        var ordered = OrderSteps(steps);
        return GetCurrentActionableStepCore(ordered) ?? GetCurrentActiveStepCore(ordered);
    }

    public static bool AllPriorStepsCompleted(EvaluationStep step, IEnumerable<EvaluationStep> allSteps)
    {
        var order = GetStepOrder(step);
        return allSteps
            .Where(s => GetStepOrder(s) < order)
            .All(s => IsCompletedStatus(s.Status));
    }

    public static void ReopenReturnedStep(EvaluationStep step, ApplicationDbContext db)
    {
        if (!IsRejectedStatus(step.Status))
            return;

        step.Status = EvaluationStatusConstants.Pending;
        step.CompletedAt = null;
        step.RejectReason = null;
    }

    public static EvaluationStep? GetNextStep(EvaluationStep completedStep, IEnumerable<EvaluationStep> allSteps)
    {
        var order = GetStepOrder(completedStep);
        return OrderSteps(allSteps).FirstOrDefault(s => GetStepOrder(s) > order);
    }

    /// <summary>
    /// Sau khi NV (hoặc bước trước) nộp lại, mở lại bước vừa bị trả về để người duyệt chấm lại.
    /// </summary>
    public static void ReopenNextStepAfterCompletion(
        Evaluation evaluation,
        EvaluationStep completedStep,
        ApplicationDbContext db)
    {
        var next = GetNextStep(completedStep, evaluation.Steps);
        if (next != null)
            ReopenReturnedStep(next, db);
    }

    /// <summary>
    /// Sửa phiếu kẹt: NV đã nộp lại nhưng bước trả về vẫn Rejected (dữ liệu trước khi có fix).
    /// </summary>
    public static bool TryRepairStuckReturn(Evaluation evaluation, ApplicationDbContext db)
    {
        var ordered = OrderSteps(evaluation.Steps);
        var current = GetCurrentActiveStepCore(ordered);
        if (current == null
            || !IsRejectedStatus(current.Status)
            || !AllPriorStepsCompleted(current, evaluation.Steps))
            return false;

        ReopenReturnedStep(current, db);
        return true;
    }

    /// <summary>Phiếu QL cấp trung cũ thiếu bước Nhân sự tự đánh giá trên EvaluationSteps.</summary>
    public static async Task<bool> TryRepairQlCapTrungSelfDeclareStepAsync(Evaluation evaluation, ApplicationDbContext db, CancellationToken cancellationToken)
    {
        if (!string.Equals(evaluation.Template.TargetRole, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase))
            return false;

        if (evaluation.Steps.Any(s =>
                string.Equals(s.WorkflowStep?.AssignedRole, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase)))
            return false;

        var workflowStep = await db.WorkflowSteps
            .AsNoTracking()
            .FirstOrDefaultAsync(ws =>
                ws.WorkflowId == evaluation.Template.WorkflowId
                && string.Equals(ws.AssignedRole, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase),
                cancellationToken);

        if (workflowStep == null)
            return false;

        foreach (var step in evaluation.Steps)
            step.StepOrder++;

        evaluation.Steps.Add(new EvaluationStep
        {
            EvaluationId = evaluation.Id,
            WorkflowStepId = workflowStep.Id,
            StepName = workflowStep.StepName,
            StepOrder = 0,
            Status = EvaluationStatusConstants.Pending,
            AssigneeId = evaluation.EvaluateeId
        });

        return true;
    }
}
