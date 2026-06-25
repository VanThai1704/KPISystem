using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Services;

/// <summary>Logic tính điểm, quyền chấm điểm, và các thao tác trên EvaluationStep.</summary>
public sealed partial class EvaluationService
{
    private sealed record EvaluationScoringCapabilities(
        bool CanScoreAsMiddleManager,
        bool CanScoreAsHr,
        bool CanScoreAsSeniorManager,
        bool AllowDualHrQlttEdit,
        bool AllowDualHrQlttSubmit,
        bool AllowDualHrSmEdit,
        bool AllowDualHrSmSubmit,
        bool AllowDualQlttQlccEdit,
        bool AllowDualQlttQlccSubmit)
    {
        /// <summary>Map sang model đọc được cho /pending (không phải quyền từng cột điểm).</summary>
        public EvaluationActorCapabilities ToActorCapabilities() =>
            new(
                CanScoreAsMiddleManager,
                CanScoreAsHr,
                CanScoreAsSeniorManager,
                AllowDualHrQlttSubmit,
                AllowDualHrSmEdit);
    }

    private static EvaluationScoringCapabilities ComputeScoringCapabilities(
        int userId,
        IReadOnlyList<string> actorRoles,
        ReportingLine? reportingLine,
        HrAssignment? hrAssignment,
        IEnumerable<EvaluationStep> steps,
        bool hasQlccApprovalPermission = true)
    {
        var hasHrRole = actorRoles.Contains(RoleConstants.HR);
        var hasMmRole = actorRoles.Contains(RoleConstants.MiddleManager);
        var hasSmRole = actorRoles.Contains(RoleConstants.SeniorManager);
        var isQlttAssignee = reportingLine?.MiddleManagerId == userId;
        var isHrAssignee = hrAssignment?.HrUserId is > 0 && hrAssignment.HrUserId == userId;
        var isSmAssignee = reportingLine?.SeniorManagerId == userId;

        var hasDualHrQltt = EvaluationWorkflowHelper.CanDualScoreHrAndQltt(actorRoles);
        var hasDualHrSm = EvaluationWorkflowHelper.CanDualScoreHrAndSeniorManager(actorRoles);

        // Chỉ chấm khi đúng role JWT và đúng phân công trên reporting line / HR assignment.
        var canScoreMm = hasMmRole && isQlttAssignee;
        var canScoreHr = hasHrRole && isHrAssignee;
        var canScoreSm = hasSmRole && isSmAssignee;

        if (hasDualHrQltt)
        {
            canScoreMm = hasMmRole && isQlttAssignee;
            canScoreHr = hasHrRole && isHrAssignee;
        }

        if (hasDualHrSm)
        {
            canScoreHr = hasHrRole && isHrAssignee;
            canScoreSm = hasSmRole && isSmAssignee;
        }

        if (!hasQlccApprovalPermission)
            canScoreSm = false;

        var allowDualHrQlttEdit = canScoreMm && canScoreHr && EvaluationWorkflowHelper.IsDualHrQlttEditWindow(steps);
        var allowDualHrQlttSubmit = canScoreMm && canScoreHr && EvaluationWorkflowHelper.IsDualHrQlttScoreWindow(steps);
        var allowDualHrSmEdit = canScoreHr && canScoreSm && EvaluationWorkflowHelper.IsDualHrSmEditWindow(steps);
        var allowDualHrSmSubmit = canScoreHr && canScoreSm && EvaluationWorkflowHelper.IsDualHrSmScoreWindow(steps);

        // Phiếu QL cấp trung: user vừa QLTT vừa QLCC chấm + duyệt song song (quy trình không có HR).
        var allowDualQlttQlccEdit = canScoreMm && canScoreSm && EvaluationWorkflowHelper.IsDualQlttQlccEditWindow(steps);
        var allowDualQlttQlccSubmit = canScoreMm && canScoreSm && EvaluationWorkflowHelper.IsDualQlttQlccScoreWindow(steps);

        return new EvaluationScoringCapabilities(
            canScoreMm,
            canScoreHr,
            canScoreSm,
            allowDualHrQlttEdit,
            allowDualHrQlttSubmit,
            allowDualHrSmEdit,
            allowDualHrSmSubmit,
            allowDualQlttQlccEdit,
            allowDualQlttQlccSubmit);
    }

    private async Task<EvaluationScoringCapabilities> GetScoringCapabilitiesAsync(
        Evaluation evaluation,
        int userId,
        List<string> userRoles,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var (reportingLine, hrAssignment) = await GetActiveApproverAssignmentsAsync(
            evaluation.EvaluateeId, today, cancellationToken);
        return await GetScoringCapabilitiesAsync(
            evaluation, userId, userRoles, reportingLine, hrAssignment, cancellationToken);
    }

    private async Task<EvaluationScoringCapabilities> GetScoringCapabilitiesAsync(
        Evaluation evaluation,
        int userId,
        List<string> userRoles,
        ReportingLine? reportingLine,
        HrAssignment? hrAssignment,
        CancellationToken cancellationToken)
    {
        var hasQlccApproval = await UserHasQlccApprovalPermissionAsync(
            userId, userRoles, evaluation.Template, cancellationToken);

        return ComputeScoringCapabilities(
            userId,
            WorkflowActorRoles(userRoles),
            reportingLine,
            hrAssignment,
            evaluation.Steps,
            hasQlccApproval);
    }

    private async Task ApplyScoringContextAsync(
        Dtos.EvaluationDto dto,
        Evaluation evaluation,
        int userId,
        List<string> userRoles,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var (reportingLine, hrAssignment) = await GetActiveApproverAssignmentsAsync(
            evaluation.EvaluateeId, today, cancellationToken);

        var caps = await GetScoringCapabilitiesAsync(
            evaluation, userId, userRoles, reportingLine, hrAssignment, cancellationToken);

        dto.CanScoreAsMiddleManager = caps.CanScoreAsMiddleManager;
        dto.CanScoreAsHr = caps.CanScoreAsHr;
        dto.CanScoreAsSeniorManager = caps.CanScoreAsSeniorManager;
        dto.AllowDualHrQlttScoring = caps.AllowDualHrQlttEdit;
        dto.AllowDualHrSmScoring = caps.AllowDualHrSmEdit;
        dto.AllowDualQlttQlccScoring = caps.AllowDualQlttQlccEdit;
    }

    private static (EvaluationStep? Step, string? ErrorMessage) ResolveActiveStepForRoles(
        Evaluation evaluation,
        int userId,
        List<string> userRoles,
        EvaluationScoringCapabilities caps)
    {
        var actorRoles = WorkflowActorRoles(userRoles);

        if (caps.AllowDualQlttQlccEdit)
        {
            var qlttStep = EvaluationWorkflowHelper.GetStepByRole(evaluation.Steps, RoleConstants.MiddleManager);
            if (qlttStep != null && EvaluationWorkflowHelper.StepStillNeedsScoring(qlttStep))
                return (qlttStep, null);

            var qlccStep = EvaluationWorkflowHelper.GetStepByRole(evaluation.Steps, RoleConstants.SeniorManager);
            if (qlccStep != null && EvaluationWorkflowHelper.StepStillNeedsScoring(qlccStep))
                return (qlccStep, null);
        }

        if (caps.AllowDualHrQlttEdit)
        {
            var qlttStep = EvaluationWorkflowHelper.GetStepByRole(evaluation.Steps, RoleConstants.MiddleManager);
            if (qlttStep != null && EvaluationWorkflowHelper.StepStillNeedsScoring(qlttStep))
                return (qlttStep, null);

            var hrStep = EvaluationWorkflowHelper.GetStepByRole(evaluation.Steps, RoleConstants.HR);
            if (hrStep != null && EvaluationWorkflowHelper.StepStillNeedsScoring(hrStep))
                return (hrStep, null);
        }

        if (caps.AllowDualHrSmEdit)
        {
            var hrStep = EvaluationWorkflowHelper.GetStepByRole(evaluation.Steps, RoleConstants.HR);
            if (hrStep != null && EvaluationWorkflowHelper.StepStillNeedsScoring(hrStep))
                return (hrStep, null);

            var smStep = EvaluationWorkflowHelper.GetStepByRole(evaluation.Steps, RoleConstants.SeniorManager);
            if (smStep != null && EvaluationWorkflowHelper.StepStillNeedsScoring(smStep))
                return (smStep, null);
        }

        var activeStep = EvaluationWorkflowHelper.GetCurrentActionableStep(evaluation.Steps);

        if (activeStep?.WorkflowStep == null)
            return (null, "Phiếu đánh giá đã hoàn tất toàn bộ các bước.");

        var role = activeStep.WorkflowStep.AssignedRole;

        if (string.Equals(role, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase))
        {
            if (evaluation.EvaluateeId == userId)
                return (activeStep, null);

            return (null, $"Chưa đến lượt của bạn. Hiện tại đang ở bước: {activeStep.StepName}");
        }

        // NS được đánh giá (role MiddleManager) chỉ bị chặn cột QLTT khi KHÔNG phải là QLTT được phân công.
        // Nếu chính NS được phân công làm QLTT của mình thì cho phép chấm (caps.CanScoreAsMiddleManager = true).
        if (string.Equals(role, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase)
            && evaluation.EvaluateeId == userId
            && string.Equals(evaluation.Template.TargetRole, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase)
            && !caps.CanScoreAsMiddleManager)
        {
            return (null, "Vui lòng hoàn thành phần NS tự đánh giá và nộp phiếu. QLTT sẽ chấm ở cột QLTT đánh giá.");
        }

        if (RoleCanActOnStep(caps, role))
            return (activeStep, null);

        if (EvaluationWorkflowHelper.HasFinishedAllActorSteps(evaluation.Steps, actorRoles))
            return (null, "Bạn đã hoàn thành phần đánh giá của mình.");

        return (null, $"Chưa đến lượt của bạn. Hiện tại đang ở bước: {activeStep.StepName}");
    }

    private static (HashSet<string> Roles, string? Error) BuildEditableRolesForDraft(
        Evaluation evaluation,
        int userId,
        List<string> userRoles,
        EvaluationScoringCapabilities caps)
    {
        var editableRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (EvaluationWorkflowHelper.TryGetDualHrQlttStepsForDraft(
                evaluation.Steps, caps.CanScoreAsMiddleManager, caps.CanScoreAsHr,
                out var qlttStep, out var hrStep))
        {
            AddRoleIfStepOpen(editableRoles, qlttStep, RoleConstants.MiddleManager);
            AddRoleIfStepOpen(editableRoles, hrStep, RoleConstants.HR);
        }
        else if (EvaluationWorkflowHelper.TryGetDualHrSmStepsForDraft(
                     evaluation.Steps, caps.CanScoreAsHr, caps.CanScoreAsSeniorManager,
                     out var hrStepSm, out var smStep))
        {
            AddRoleIfStepOpen(editableRoles, hrStepSm, RoleConstants.HR);
            AddRoleIfStepOpen(editableRoles, smStep, RoleConstants.SeniorManager);
        }
        else if (EvaluationWorkflowHelper.TryGetDualQlttQlccStepsForDraft(
                     evaluation.Steps, caps.CanScoreAsMiddleManager, caps.CanScoreAsSeniorManager,
                     out var qlttStepQlcc, out var qlccStep))
        {
            AddRoleIfStepOpen(editableRoles, qlttStepQlcc, RoleConstants.MiddleManager);
            AddRoleIfStepOpen(editableRoles, qlccStep, RoleConstants.SeniorManager);
        }
        else
        {
            var (step, stepError) = ResolveActiveStepForRoles(evaluation, userId, userRoles, caps);
            if (step == null)
                return (editableRoles, stepError ?? "Forbidden");

            editableRoles.Add(step.WorkflowStep!.AssignedRole);
        }

        ApplyParallelScoringRoles(editableRoles, caps);
        EvaluationFormAccess.EnsureEvaluateeSelfDeclareEditableRoles(editableRoles, evaluation, userId);
        return (editableRoles, null);
    }

    private static void AddRoleIfStepOpen(HashSet<string> roles, EvaluationStep? step, string role)
    {
        if (step != null && EvaluationWorkflowHelper.StepStillNeedsScoring(step))
            roles.Add(role);
    }

    private static void ApplyParallelScoringRoles(HashSet<string> roles, EvaluationScoringCapabilities caps)
    {
        if (caps.AllowDualHrQlttEdit)
        {
            if (caps.CanScoreAsMiddleManager)
                roles.Add(RoleConstants.MiddleManager);
            if (caps.CanScoreAsHr)
                roles.Add(RoleConstants.HR);
        }

        if (caps.AllowDualHrSmEdit)
        {
            if (caps.CanScoreAsHr)
                roles.Add(RoleConstants.HR);
            if (caps.CanScoreAsSeniorManager)
                roles.Add(RoleConstants.SeniorManager);
        }

        if (caps.AllowDualQlttQlccEdit)
        {
            if (caps.CanScoreAsMiddleManager)
                roles.Add(RoleConstants.MiddleManager);
            if (caps.CanScoreAsSeniorManager)
                roles.Add(RoleConstants.SeniorManager);
        }
    }

    private static bool TryGetDualHrQlttStepsForUser(
        Evaluation evaluation,
        EvaluationScoringCapabilities caps,
        out EvaluationStep? qlttStep,
        out EvaluationStep? hrStep) =>
        EvaluationWorkflowHelper.TryGetDualHrQlttSteps(
            evaluation.Steps,
            caps.CanScoreAsMiddleManager,
            caps.CanScoreAsHr,
            out qlttStep,
            out hrStep);

    private static bool TryGetDualHrQlttStepsForDraft(
        Evaluation evaluation,
        EvaluationScoringCapabilities caps,
        out EvaluationStep? qlttStep,
        out EvaluationStep? hrStep) =>
        EvaluationWorkflowHelper.TryGetDualHrQlttStepsForDraft(
            evaluation.Steps,
            caps.CanScoreAsMiddleManager,
            caps.CanScoreAsHr,
            out qlttStep,
            out hrStep);

    private static bool TryGetDualHrSmStepsForUser(
        Evaluation evaluation,
        EvaluationScoringCapabilities caps,
        out EvaluationStep? hrStep,
        out EvaluationStep? smStep) =>
        EvaluationWorkflowHelper.TryGetDualHrSmSteps(
            evaluation.Steps,
            caps.CanScoreAsHr,
            caps.CanScoreAsSeniorManager,
            out hrStep,
            out smStep);

    private static bool TryGetDualHrSmStepsForDraft(
        Evaluation evaluation,
        EvaluationScoringCapabilities caps,
        out EvaluationStep? hrStep,
        out EvaluationStep? smStep) =>
        EvaluationWorkflowHelper.TryGetDualHrSmStepsForDraft(
            evaluation.Steps,
            caps.CanScoreAsHr,
            caps.CanScoreAsSeniorManager,
            out hrStep,
            out smStep);

    private static bool RoleCanActOnStep(EvaluationScoringCapabilities caps, string role)
    {
        if (string.Equals(role, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase))
            return caps.CanScoreAsMiddleManager;
        if (string.Equals(role, RoleConstants.HR, StringComparison.OrdinalIgnoreCase))
            return caps.CanScoreAsHr;
        if (string.Equals(role, RoleConstants.SeniorManager, StringComparison.OrdinalIgnoreCase))
            return caps.CanScoreAsSeniorManager;
        return false;
    }

    private static Dictionary<string, List<Dtos.SubmitScoreDto>> SplitScoresByEvaluatorRole(
        Evaluation evaluation,
        IReadOnlyList<Dtos.SubmitScoreDto> scores)
    {
        var criterionRole = evaluation.Template.Sections
            .Where(s => string.Equals(s.SectionType, "criteria", StringComparison.OrdinalIgnoreCase))
            .SelectMany(s => s.Criteria.Select(c => new { c.Id, s.EvaluatedBy }))
            .ToDictionary(x => x.Id, x => x.EvaluatedBy);

        var result = new Dictionary<string, List<Dtos.SubmitScoreDto>>(StringComparer.OrdinalIgnoreCase)
        {
            [RoleConstants.MiddleManager] = new(),
            [RoleConstants.HR] = new()
        };

        foreach (var score in scores)
        {
            if (!criterionRole.TryGetValue(score.CriteriaId, out var evaluatedBy)
                || string.IsNullOrEmpty(evaluatedBy))
                continue;

            if (result.TryGetValue(evaluatedBy, out var list))
                list.Add(score);
        }

        return result;
    }

    private static void UpsertScores(EvaluationStep step, List<Dtos.SubmitScoreDto> scores, int evaluationId)
    {
        var now = DateTime.UtcNow;
        foreach (var scoreDto in scores)
        {
            var existingScore = step.CriteriaScores
                .FirstOrDefault(cs => cs.CriteriaId == scoreDto.CriteriaId);

            if (existingScore != null)
            {
                existingScore.Score = scoreDto.Score;
                existingScore.Comment = scoreDto.Comment;
                existingScore.ScoredAt = now;
            }
            else
            {
                step.CriteriaScores.Add(new CriteriaScore
                {
                    EvaluationId = evaluationId,
                    StepId = step.Id,
                    CriteriaId = scoreDto.CriteriaId,
                    Score = scoreDto.Score,
                    Comment = scoreDto.Comment,
                    ScoredAt = now
                });
            }
        }
    }

    private static void CompleteStep(EvaluationStep step, int userId)
    {
        step.AssigneeId ??= userId;
        step.Status = EvaluationStatusConstants.Completed;
        step.CompletedAt = DateTime.UtcNow;
    }

    private void LogStepSubmitted(int evaluationId, int actorId, EvaluationStep step)
    {
        EvaluationAuditHelper.AddLog(_db, evaluationId, actorId, EvaluationAuditActions.StepSubmitted, new EvaluationAuditPayload
        {
            StepName = step.StepName,
            AssignedRole = step.WorkflowStep?.AssignedRole ?? string.Empty
        });
    }

    private static decimal ComputePipelineTotalScore(Evaluation evaluation)
    {
        var criteriaSections = evaluation.Template.Sections
            .Where(s => string.Equals(s.SectionType, "criteria", StringComparison.OrdinalIgnoreCase))
            .ToList();

        decimal pipelineScore = 0;

        var hasMiddleManagerStep = evaluation.Steps.Any(s =>
            string.Equals(s.WorkflowStep?.AssignedRole, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase));

        foreach (var section in criteriaSections)
        {
            var targetRole = string.Equals(section.EvaluatedBy, RoleConstants.HR, StringComparison.OrdinalIgnoreCase)
                ? RoleConstants.HR
                : RoleConstants.MiddleManager;

            var lookupRole = !hasMiddleManagerStep && string.Equals(targetRole, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase)
                ? RoleConstants.SeniorManager
                : targetRole;

            decimal sectionScore = 0;
            decimal criteriaWeightSum = 0;

            foreach (var criterion in section.Criteria)
            {
                var score = evaluation.Steps
                    .Where(s => string.Equals(s.WorkflowStep?.AssignedRole, lookupRole, StringComparison.OrdinalIgnoreCase))
                    .SelectMany(s => s.CriteriaScores)
                    .FirstOrDefault(cs => cs.CriteriaId == criterion.Id)?.Score ?? 0;

                sectionScore += score * criterion.Weight;
                criteriaWeightSum += criterion.Weight;
            }

            if (criteriaWeightSum > 0)
                sectionScore /= criteriaWeightSum;

            pipelineScore += sectionScore * (section.Weight / 100m);
        }

        return pipelineScore;
    }

    private void CompleteEvaluationWithTotal(Evaluation evaluation, EvaluationStep seniorManagerStep, int userId, decimal totalScore)
    {
        if (seniorManagerStep.Status != EvaluationStatusConstants.Completed)
        {
            seniorManagerStep.Status = EvaluationStatusConstants.Completed;
            seniorManagerStep.CompletedAt = DateTime.UtcNow;
            seniorManagerStep.AssigneeId ??= userId;
        }

        if (evaluation.Status == EvaluationStatusConstants.Draft)
            evaluation.Status = EvaluationStatusConstants.InProgress;

        evaluation.TotalScore = totalScore;
        evaluation.Status = EvaluationStatusConstants.Completed;
        evaluation.CompletedAt = DateTime.UtcNow;

        EvaluationAuditHelper.AddLog(_db, evaluation.Id, userId, EvaluationAuditActions.EvaluationCompleted, new EvaluationAuditPayload
        {
            StepName = seniorManagerStep.StepName,
            AssignedRole = RoleConstants.SeniorManager
        });
    }
}
