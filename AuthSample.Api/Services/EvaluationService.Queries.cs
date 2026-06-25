using AuthSample.Api.Data;
using AuthSample.Api.Dtos;
using AuthSample.Api.Extensions;
using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Services;

/// <summary>DB queries, data loading, và validation cho Evaluation.</summary>
public sealed partial class EvaluationService
{
    private IQueryable<Evaluation> EvaluationDetailQuery() =>
        _db.Evaluations.IncludeFullGraph();

    private Task<Evaluation?> LoadEvaluationGraphAsync(int id, bool trackChanges, CancellationToken cancellationToken)
    {
        var query = EvaluationDetailQuery();
        if (!trackChanges)
            query = query.AsNoTracking();

        return query.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    private async Task TryRepairWorkflowStepsAsync(Evaluation evaluation, CancellationToken cancellationToken)
    {
        if (!EvaluationWorkflowHelper.TryRepairStuckReturn(evaluation, _db)
            && !EvaluationWorkflowHelper.TryRepairParallelHrQlttSteps(evaluation, _db)
            && !EvaluationWorkflowHelper.TryRepairParallelHrSmSteps(evaluation, _db)
            && !EvaluationWorkflowHelper.TryRepairParallelQlttQlccSteps(evaluation, _db)
            && !await EvaluationWorkflowHelper.TryRepairQlCapTrungSelfDeclareStepAsync(evaluation, _db, cancellationToken))
            return;

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<EvaluationDto?> GetEvaluationDetailsAsync(int id, int userId, List<string> userRoles, CancellationToken cancellationToken)
    {
        var evaluation = await LoadEvaluationGraphAsync(id, trackChanges: false, cancellationToken);
        if (evaluation == null)
            return null;

        return MapToDto(evaluation, userId, userRoles);
    }

    private async Task<List<Evaluation>> LoadPendingEvaluationCandidatesAsync(
        int userId,
        List<string> userRoles,
        CancellationToken cancellationToken) =>
        await ApplyEvaluationListScope(_db.Evaluations.AsNoTracking(), userId, userRoles)
            .Where(e => e.Status != EvaluationStatusConstants.Completed)
            .Include(e => e.Evaluatee)
            .ThenInclude(u => u.Department)
            .Include(e => e.Template)
            .Include(e => e.Period)
            .Include(e => e.Steps)
            .ThenInclude(s => s.WorkflowStep)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// /pending: scope → phân công (batch) → bước actionable trên EvaluationSteps → đúng người chấm.
    /// </summary>
    private async Task<List<EvaluationListDto>> BuildPendingEvaluationListAsync(
        int userId,
        List<string> userRoles,
        List<string> actorRoles,
        CancellationToken cancellationToken)
    {
        var candidates = await LoadPendingEvaluationCandidatesAsync(userId, userRoles, cancellationToken);
        if (candidates.Count == 0)
            return new List<EvaluationListDto>();

        var actorContext = PendingActorContext.From(userId, actorRoles);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var evaluateeIds = candidates.Select(e => e.EvaluateeId).Distinct().ToList();
        var assignmentMap = await GetActiveApproverAssignmentsBatchAsync(evaluateeIds, today, cancellationToken);
        var qlccApprovedTemplateIds = actorContext.HasSmRole && !actorContext.HasAdminRole
            ? await GetQlccApprovedTemplateIdsAsync(userId, cancellationToken)
            : null;

        var pending = new List<EvaluationListDto>();
        foreach (var evaluation in candidates)
        {
            assignmentMap.TryGetValue(evaluation.EvaluateeId, out var assignments);
            var hasQlccApproval = ResolveQlccApprovalPermission(
                actorContext.HasAdminRole,
                evaluation.Template,
                qlccApprovedTemplateIds);
            var actorOnEvaluation = ComputeActorCapabilitiesForPending(
                actorContext,
                assignments.ReportingLine,
                assignments.HrAssignment,
                evaluation.Steps,
                hasQlccApproval);

            if (!EvaluationWorkflowHelper.IsPendingForActor(
                    evaluation.Steps,
                    actorOnEvaluation,
                    actorRoles,
                    evaluation.EvaluateeId,
                    userId))
                continue;

            var actionableStep = EvaluationWorkflowHelper.GetCurrentActionableStep(evaluation.Steps);
            pending.Add(MapToPendingListDto(evaluation, actionableStep));
        }

        pending.Sort((a, b) => b.CreatedAt.CompareTo(a.CreatedAt));
        return pending;
    }

    private static EvaluationActorCapabilities ComputeActorCapabilitiesForPending(
        PendingActorContext ctx,
        ReportingLine? reportingLine,
        HrAssignment? hrAssignment,
        IEnumerable<EvaluationStep> steps,
        bool hasQlccApprovalPermission)
    {
        var isQlttAssignee = reportingLine?.MiddleManagerId == ctx.UserId;
        var isHrAssignee = hrAssignment?.HrUserId is > 0 && hrAssignment.HrUserId == ctx.UserId;
        var isSmAssignee = reportingLine?.SeniorManagerId == ctx.UserId;

        var canActMm = ctx.HasMmRole && (isQlttAssignee || (!ctx.HasHrRole && !ctx.HasSmRole));
        var canActHr = ctx.HasHrRole && (isHrAssignee || (!ctx.HasMmRole && !ctx.HasSmRole));
        var canActSm = ctx.HasSmRole && (isSmAssignee || (!ctx.HasHrRole && !ctx.HasMmRole)) && hasQlccApprovalPermission;

        if (ctx.HasDualHrQltt)
        {
            canActMm = ctx.HasMmRole && isQlttAssignee;
            canActHr = ctx.HasHrRole && isHrAssignee;
        }

        if (ctx.HasDualHrSm)
        {
            canActHr = ctx.HasHrRole && isHrAssignee;
            canActSm = ctx.HasSmRole && isSmAssignee && hasQlccApprovalPermission;
        }

        return new EvaluationActorCapabilities(
            canActMm,
            canActHr,
            canActSm,
            canActMm && canActHr && EvaluationWorkflowHelper.IsDualHrQlttScoreWindow(steps),
            canActHr && canActSm && EvaluationWorkflowHelper.IsDualHrSmEditWindow(steps));
    }

    private IQueryable<Evaluation> ApplyEvaluationListScope(IQueryable<Evaluation> query, int userId, List<string> userRoles)
    {
        if (userRoles.Contains(RoleConstants.Admin))
            return query;

        var isHr = userRoles.Contains(RoleConstants.HR);
        var isMiddleManager = userRoles.Contains(RoleConstants.MiddleManager);
        var isSeniorManager = userRoles.Contains(RoleConstants.SeniorManager);
        var today = DateOnly.FromDateTime(DateTime.Today);

        return query.Where(e =>
            e.EvaluateeId == userId
            || (isHr && _db.HrAssignments.Any(ha =>
                ha.HrUserId == userId
                && ha.EmployeeId == e.EvaluateeId
                && (ha.EffectiveTo == null || ha.EffectiveTo >= today)))
            || _db.ReportingLines.Any(r =>
                r.EmployeeId == e.EvaluateeId
                && r.EffectiveFrom <= today
                && (r.EffectiveTo == null || r.EffectiveTo >= today)
                && ((isMiddleManager && r.MiddleManagerId == userId)
                    || (isSeniorManager && r.SeniorManagerId == userId))));
    }

    private async Task<List<EvaluationListDto>> ToEvaluationListAsync(
        IQueryable<Evaluation> query,
        List<string> userRoles,
        CancellationToken cancellationToken)
    {
        var evaluations = await ProjectToEvaluationListDto(query.OrderByDescending(e => e.CreatedAt))
            .ToListAsync(cancellationToken);

        HideScoresForEmployeeOnly(evaluations, userRoles);
        return evaluations;
    }

    private async Task<PagedResultDto<EvaluationListDto>> ToEvaluationListPageAsync(
        IQueryable<Evaluation> query,
        int page,
        int pageSize,
        List<string> userRoles,
        CancellationToken cancellationToken)
    {
        var ordered = query.OrderByDescending(e => e.CreatedAt);
        var totalCount = await ordered.CountAsync(cancellationToken);

        var evaluations = await ProjectToEvaluationListDto(ordered)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        HideScoresForEmployeeOnly(evaluations, userRoles);

        return new PagedResultDto<EvaluationListDto>
        {
            Items = evaluations,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    private async Task<(ReportingLine? ReportingLine, HrAssignment? HrAssignment)> GetActiveApproverAssignmentsAsync(
        int employeeId,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var reportingLine = await _db.ReportingLines
            .AsNoTracking()
            .Where(r => r.EmployeeId == employeeId
                        && r.EffectiveFrom <= today
                        && (r.EffectiveTo == null || r.EffectiveTo >= today))
            .OrderByDescending(r => r.EffectiveFrom)
            .ThenByDescending(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var hrAssignment = await _db.HrAssignments
            .AsNoTracking()
            .Where(h => h.ScopeType == "employee"
                        && h.EmployeeId == employeeId
                        && h.HrUserId != 0
                        && h.EffectiveFrom <= today
                        && (h.EffectiveTo == null || h.EffectiveTo >= today))
            .OrderByDescending(h => h.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);

        return (reportingLine, hrAssignment);
    }

    private async Task<Dictionary<int, (ReportingLine? ReportingLine, HrAssignment? HrAssignment)>> GetActiveApproverAssignmentsBatchAsync(
        IReadOnlyCollection<int> employeeIds,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<int, (ReportingLine? ReportingLine, HrAssignment? HrAssignment)>();
        if (employeeIds.Count == 0)
            return result;

        var idList = employeeIds.Distinct().ToList();

        var reportingLines = await _db.ReportingLines
            .AsNoTracking()
            .Where(r => idList.Contains(r.EmployeeId)
                        && r.EffectiveFrom <= today
                        && (r.EffectiveTo == null || r.EffectiveTo >= today))
            .ToListAsync(cancellationToken);

        foreach (var group in reportingLines.GroupBy(r => r.EmployeeId))
        {
            var line = group
                .OrderByDescending(r => r.EffectiveFrom)
                .ThenByDescending(r => r.Id)
                .First();
            result[group.Key] = (line, null);
        }

        var hrAssignments = await _db.HrAssignments
            .AsNoTracking()
            .Where(h => h.ScopeType == "employee"
                        && h.EmployeeId != null
                        && idList.Contains(h.EmployeeId.Value)
                        && h.HrUserId != 0
                        && h.EffectiveFrom <= today
                        && (h.EffectiveTo == null || h.EffectiveTo >= today))
            .ToListAsync(cancellationToken);

        foreach (var group in hrAssignments.GroupBy(h => h.EmployeeId!.Value))
        {
            var assignment = group.OrderByDescending(h => h.EffectiveFrom).First();
            result.TryGetValue(group.Key, out var existing);
            result[group.Key] = (existing.ReportingLine, assignment);
        }

        foreach (var employeeId in idList)
        {
            if (!result.ContainsKey(employeeId))
                result[employeeId] = (null, null);
        }

        return result;
    }

    /// <summary>Doc KPI §3: QLCC phê duyệt cuối mẫu NV / QL cấp trung chỉ khi được cấp quyền.</summary>
    private static bool TemplateRequiresQlccApprovalGrant(FormTemplate template) =>
        template.RequiresSeniorMgr
        && (string.Equals(template.TargetRole, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase)
            || string.Equals(template.TargetRole, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase));

    private async Task<HashSet<int>> GetQlccApprovedTemplateIdsAsync(int userId, CancellationToken cancellationToken) =>
        (await _db.ApproverPermissions.AsNoTracking()
            .Where(p => p.UserId == userId && p.CanApprove)
            .Select(p => p.TemplateId)
            .ToListAsync(cancellationToken))
        .ToHashSet();

    private async Task<bool> UserHasQlccApprovalPermissionAsync(
        int userId,
        List<string> userRoles,
        FormTemplate template,
        CancellationToken cancellationToken)
    {
        if (userRoles.Contains(RoleConstants.Admin) || !TemplateRequiresQlccApprovalGrant(template))
            return true;

        return await _db.ApproverPermissions.AsNoTracking()
            .AnyAsync(
                p => p.UserId == userId && p.TemplateId == template.Id && p.CanApprove,
                cancellationToken);
    }

    private static bool ResolveQlccApprovalPermission(
        bool isAdmin,
        FormTemplate template,
        HashSet<int>? qlccApprovedTemplateIds)
    {
        if (isAdmin || !TemplateRequiresQlccApprovalGrant(template))
            return true;

        return qlccApprovedTemplateIds != null && qlccApprovedTemplateIds.Contains(template.Id);
    }

    private static string? BuildRequiredApproverError(
        FormTemplate template,
        ReportingLine? reportingLine,
        HrAssignment? hrAssignment,
        bool forSubmit,
        bool requireQlttAndHrAlways = false)
    {
        var missing = new List<string>();

        var needQltt = requireQlttAndHrAlways || template.RequiresDirectMgr;
        var needHr = requireQlttAndHrAlways || template.RequiresHr;

        if (needQltt && reportingLine?.MiddleManagerId is not (> 0))
            missing.Add("QLTT");

        if (needHr && hrAssignment?.HrUserId is not (> 0))
            missing.Add("HR phụ trách");

        if (template.RequiresSeniorMgr && reportingLine?.SeniorManagerId is not (> 0))
            missing.Add("QLCC");

        if (missing.Count == 0)
            return null;

        var rolesText = string.Join(", ", missing);
        return forSubmit
            ? $"Chưa được phân công {rolesText}. Vui lòng liên hệ Admin để hoàn tất phân công trước khi nộp phiếu."
            : $"Chưa được phân công {rolesText}. Vui lòng liên hệ Admin để hoàn tất phân công trước khi tạo phiếu đánh giá.";
    }

    private static bool IsFormFieldVisible(
        ICollection<FormField> allFields,
        FormField field,
        ICollection<EvaluationFormFieldValue> values)
    {
        if (field.ParentFieldId is not int parentId)
            return true;

        var parent = allFields.FirstOrDefault(f => f.Id == parentId);
        return EvaluationSalaryAdjustmentValidation.IsFieldVisibleByAncestors(allFields, field, values);
    }

    private static bool IsFormFieldValueMissing(FormField field, string? value) =>
        EvaluationFormFieldRules.IsFieldValueMissing(field.FieldType, value);

    private static string? ValidatePurposeSelection(Evaluation evaluation, string role) =>
        EvaluationPurposeValidation.ValidateEvaluation(evaluation, role);

    private static string? ValidateSubmissionContent(
        Evaluation evaluation,
        EvaluationStep step,
        IReadOnlyList<SubmitScoreDto> submittedScores)
    {
        var role = step.WorkflowStep.AssignedRole;
        var missingFields = new List<string>();

        foreach (var section in evaluation.Template.Sections.Where(s =>
                     string.Equals(s.SectionType, "freetext", StringComparison.OrdinalIgnoreCase)))
        {
            foreach (var field in section.FormFields.Where(f =>
                         f.IsRequired
                         && !string.Equals(f.FieldType, "group", StringComparison.OrdinalIgnoreCase)
                         && string.Equals(f.AssignedRole, role, StringComparison.OrdinalIgnoreCase)))
            {
                if (!IsFormFieldVisible(section.FormFields, field, evaluation.FormFieldValues))
                    continue;

                var value = evaluation.FormFieldValues.FirstOrDefault(v => v.FormFieldId == field.Id)?.Value;
                if (IsFormFieldValueMissing(field, value))
                    missingFields.Add(field.Label);
            }
        }

        if (missingFields.Count > 0)
        {
            var preview = string.Join(", ", missingFields.Take(5));
            if (missingFields.Count > 5)
                preview += "...";
            return $"Chưa điền đủ nội dung bắt buộc: {preview}";
        }

        var purposeError = ValidatePurposeSelection(evaluation, role);
        if (purposeError != null)
            return purposeError;

        var salaryError = EvaluationSalaryAdjustmentValidation.Validate(evaluation, role);
        if (salaryError != null)
            return salaryError;

        var hasMiddleManagerStep = evaluation.Steps.Any(s =>
            string.Equals(s.WorkflowStep?.AssignedRole, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase));

        var missingCriteria = new List<string>();
        foreach (var section in evaluation.Template.Sections.Where(s =>
                     string.Equals(s.SectionType, "criteria", StringComparison.OrdinalIgnoreCase)))
        {
            var roleMustScore = string.Equals(role, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase)
                                || string.Equals(section.EvaluatedBy, role, StringComparison.OrdinalIgnoreCase)
                                || (!hasMiddleManagerStep
                                    && string.Equals(role, RoleConstants.SeniorManager, StringComparison.OrdinalIgnoreCase)
                                    && string.Equals(section.EvaluatedBy, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase));

            if (!roleMustScore)
                continue;

            foreach (var criterion in section.Criteria)
            {
                var hasScore = submittedScores.Any(s => s.CriteriaId == criterion.Id)
                               || evaluation.Steps.SelectMany(s => s.CriteriaScores).Any(cs => cs.CriteriaId == criterion.Id);

                if (!hasScore)
                    missingCriteria.Add(criterion.Name);
            }
        }

        if (missingCriteria.Count > 0)
        {
            var preview = string.Join(", ", missingCriteria.Take(3));
            if (missingCriteria.Count > 3)
                preview += "...";
            return $"Chưa chấm đủ điểm ({missingCriteria.Count} tiêu chí): {preview}";
        }

        return null;
    }

    private async Task<Dictionary<string, User>> ResolveStepApproverUsersAsync(
        User evaluatee,
        ReportingLine? reportingLine,
        HrAssignment? hrAssignment,
        CancellationToken cancellationToken)
    {
        var map = new Dictionary<string, User>(StringComparer.OrdinalIgnoreCase)
        {
            [RoleConstants.Employee] = evaluatee
        };

        var userIds = new HashSet<int>();
        if (reportingLine?.MiddleManagerId is int middleManagerId && middleManagerId > 0)
            userIds.Add(middleManagerId);
        if (reportingLine?.SeniorManagerId is int seniorManagerId && seniorManagerId > 0)
            userIds.Add(seniorManagerId);
        if (hrAssignment?.HrUserId is int hrUserId && hrUserId > 0)
            userIds.Add(hrUserId);

        if (userIds.Count == 0)
            return map;

        var users = await _db.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        if (reportingLine?.MiddleManagerId is int mmId && users.TryGetValue(mmId, out var mm))
            map[RoleConstants.MiddleManager] = mm;

        if (reportingLine?.SeniorManagerId is int smId && users.TryGetValue(smId, out var sm))
            map[RoleConstants.SeniorManager] = sm;

        if (hrAssignment?.HrUserId is int hrId && users.TryGetValue(hrId, out var hr))
            map[RoleConstants.HR] = hr;

        return map;
    }
}
