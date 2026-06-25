using AuthSample.Api.Data;
using AuthSample.Api.Dtos;
using AuthSample.Api.Extensions;
using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AuthSample.Api.Services;

public sealed partial class EvaluationService : IEvaluationService
{
    private readonly ApplicationDbContext _db;
    private readonly KpiLookupCache _cache;
    private readonly IUserService _userService;
    private readonly ILogger<EvaluationService> _logger;

    public EvaluationService(ApplicationDbContext db, KpiLookupCache cache, IUserService userService, ILogger<EvaluationService> logger)
    {
        _db = db;
        _cache = cache;
        _userService = userService;
        _logger = logger;
    }

    public Task<List<EvaluationPeriodDto>> GetPeriodsAsync(string? periodType, bool includeExpired, int userId, List<string> userRoles, CancellationToken cancellationToken) =>
        LoadPeriodsAsync(periodType, includeExpired, userRoles, cancellationToken);

    private async Task<List<EvaluationPeriodDto>> LoadPeriodsAsync(string? periodType, bool includeExpired, List<string> userRoles, CancellationToken cancellationToken)
    {
        var showExpired = includeExpired && userRoles.Contains(RoleConstants.Admin);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var typeFilter = string.IsNullOrWhiteSpace(periodType) ? null : periodType.Trim().ToLowerInvariant();

        var query = _db.EvaluationPeriods.AsNoTracking();
        // Collation DB là CI (case-insensitive) + PeriodType đã chuẩn hóa lowercase → so sánh trực tiếp, không cần ToLower (sargable).
        if (typeFilter != null)
            query = query.Where(p => p.PeriodType == typeFilter);

        query = query.Where(p => p.IsActive);

        if (!showExpired)
            query = query.Where(p => p.StartDate <= today && p.EndDate >= today);

        return await query
            .Select(p => new EvaluationPeriodDto
            {
                Id = p.Id,
                Name = p.Name,
                PeriodType = p.PeriodType,
                StartDate = p.StartDate,
                EndDate = p.EndDate,
                IsActive = p.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public Task<List<EvaluationListDto>> GetEvaluationsAsync(string? status, string? search, int? departmentId, int? periodId, int? templateId, int userId, List<string> userRoles, CancellationToken cancellationToken) =>
        ToEvaluationListAsync(BuildFilteredEvaluationListQuery(status, search, departmentId, periodId, templateId, userId, userRoles), userRoles, cancellationToken);

    public async Task<PagedResultDto<EvaluationListDto>> GetEvaluationsPageAsync(
        int page,
        int pageSize,
        string? status,
        string? search,
        int? departmentId,
        int? periodId,
        int? templateId,
        int userId,
        List<string> userRoles,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = BuildFilteredEvaluationListQuery(status, search, departmentId, periodId, templateId, userId, userRoles);
        return await ToEvaluationListPageAsync(query, page, pageSize, userRoles, cancellationToken);
    }

    private IQueryable<Evaluation> BuildFilteredEvaluationListQuery(
        string? status,
        string? search,
        int? departmentId,
        int? periodId,
        int? templateId,
        int userId,
        List<string> userRoles)
    {
        var query = ApplyEvaluationListScope(_db.Evaluations.AsNoTracking(), userId, userRoles);

        if (!string.IsNullOrEmpty(status))
            query = query.Where(e => e.Status == status);

        if (!string.IsNullOrEmpty(search))
        {
            // Collation DB là CI → LIKE đã không phân biệt hoa/thường; bỏ ToLower trên cột để tận dụng index.
            var term = search.Trim();
            query = query.Where(e => e.Evaluatee.FullName.Contains(term)
                || e.Evaluatee.EmployeeCode != null && e.Evaluatee.EmployeeCode.Contains(term));
        }

        if (departmentId.HasValue)
            query = query.Where(e => e.Evaluatee.DepartmentId == departmentId);

        if (periodId.HasValue)
            query = query.Where(e => e.PeriodId == periodId.Value);

        if (templateId.HasValue)
            query = query.Where(e => e.TemplateId == templateId.Value);

        return query;
    }

    public async Task<List<EvaluationListDto>> GetPendingEvaluationsAsync(int userId, List<string> userRoles, CancellationToken cancellationToken)
    {
        var actorRoles = WorkflowActorRoles(userRoles);
        if (actorRoles.Count == 0)
            return new List<EvaluationListDto>();

        var pending = await BuildPendingEvaluationListAsync(userId, userRoles, actorRoles, cancellationToken);
        HideScoresForEmployeeOnly(pending, userRoles);
        return pending;
    }

    public async Task<List<EvaluationListDto>> GetMyCreatedEvaluationsAsync(int userId, List<string> userRoles, CancellationToken cancellationToken)
    {
        var query = _db.Evaluations.AsNoTracking().Where(e => e.EvaluateeId == userId);
        return await ToEvaluationListAsync(query, userRoles, cancellationToken);
    }

    public Task<List<FormTemplateDto>> GetTemplatesAsync(int userId, List<string> userRoles, CancellationToken cancellationToken)
    {
        var roleKey = string.Join(',', userRoles.OrderBy(r => r));
        return _cache.GetOrLoadAsync($"templates:{roleKey}", () => LoadTemplatesAsync(userRoles, cancellationToken));
    }

    private async Task<List<FormTemplateDto>> LoadTemplatesAsync(List<string> userRoles, CancellationToken cancellationToken)
    {
        // Chỉ metadata — không tải sections/criteria (dùng khi tạo phiếu / dropdown)
        return await _db.FormTemplates
            .AsNoTracking()
            .Where(t => t.IsActive && (userRoles.Contains(RoleConstants.Admin) || userRoles.Contains(t.TargetRole)))
            .Select(t => new FormTemplateDto
            {
                Id = t.Id,
                Name = t.Name,
                TargetRole = t.TargetRole,
                IsActive = t.IsActive,
                RequiresDirectMgr = t.RequiresDirectMgr,
                RequiresHr = t.RequiresHr,
                RequiresSeniorMgr = t.RequiresSeniorMgr,
                Sections = new List<FormSectionDto>()
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<EvaluationDto>> CreateEvaluationAsync(CreateEvaluationDto dto, int userId, List<string> userRoles, CancellationToken cancellationToken)
    {
        var template = await _db.FormTemplates
            .Include(t => t.Workflow)
            .ThenInclude(w => w.Steps)
            .Include(t => t.Sections)
            .ThenInclude(s => s.Criteria)
            .Include(t => t.Sections)
            .ThenInclude(s => s.FormFields)
            .FirstOrDefaultAsync(t => t.Id == dto.TemplateId && t.IsActive, cancellationToken);

        if (template == null)
            return ServiceResult<EvaluationDto>.NotFound("Template not found or inactive");

        if (!userRoles.Contains(RoleConstants.Admin)
            && !userRoles.Contains(template.TargetRole))
            return ServiceResult<EvaluationDto>.Forbidden("Bạn không có quyền tạo phiếu với mẫu đánh giá này.");

        if (template.Workflow?.Steps == null || !template.Workflow.Steps.Any())
            return ServiceResult<EvaluationDto>.Fail("Template workflow is not properly configured. No steps found.");

        var period = await _db.EvaluationPeriods
            .FirstOrDefaultAsync(p => p.Id == dto.PeriodId && p.IsActive, cancellationToken);

        if (period == null)
            return ServiceResult<EvaluationDto>.NotFound("Period not found or inactive");

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (!userRoles.Contains(RoleConstants.Admin))
        {
            if (period.StartDate > today)
                return ServiceResult<EvaluationDto>.Fail($"Kỳ đánh giá chưa bắt đầu (từ {period.StartDate:dd/MM/yyyy}). Không thể tạo phiếu mới.");
            if (period.EndDate < today)
                return ServiceResult<EvaluationDto>.Fail($"Kỳ đánh giá đã kết thúc (đến {period.EndDate:dd/MM/yyyy}). Không thể tạo phiếu mới.");
        }

        var existing = await _db.Evaluations
            .FirstOrDefaultAsync(e => e.EvaluateeId == userId
                                   && e.PeriodId == dto.PeriodId
                                   && e.TemplateId == dto.TemplateId, cancellationToken);

        if (existing != null)
            return ServiceResult<EvaluationDto>.Fail("Evaluation already exists for this period and template", ErrorTypes.Conflict);

        var (reportingLine, hrAssignment) = await GetActiveApproverAssignmentsAsync(userId, today, cancellationToken);

        if (!userRoles.Contains(RoleConstants.Admin))
        {
            var approverError = BuildRequiredApproverError(
                template, reportingLine, hrAssignment, forSubmit: false, requireQlttAndHrAlways: false);
            if (approverError != null)
                return ServiceResult<EvaluationDto>.Fail(approverError);
        }

        var evaluation = new Evaluation
        {
            EvaluateeId = userId,
            TemplateId = dto.TemplateId,
            PeriodId = dto.PeriodId,
            Status = EvaluationStatusConstants.Draft,
            CreatedAt = DateTime.UtcNow
        };

        _db.Evaluations.Add(evaluation);
        await _db.SaveChangesAsync(cancellationToken);

        var steps = template.Workflow.Steps
            .Where(s => ShouldIncludeWorkflowStep(s, template, reportingLine))
            .Select(s => new EvaluationStep
            {
                EvaluationId = evaluation.Id,
                WorkflowStepId = s.Id,
                StepName = s.StepName,
                StepOrder = s.StepOrder,
                Status = EvaluationStatusConstants.Pending,
                AssigneeId = s.AssignedRole == RoleConstants.Employee ? userId :
                              s.AssignedRole == RoleConstants.MiddleManager ? reportingLine?.MiddleManagerId :
                              s.AssignedRole == RoleConstants.HR ? hrAssignment?.HrUserId :
                              s.AssignedRole == RoleConstants.SeniorManager
                                  ? (reportingLine?.SeniorManagerId ?? reportingLine?.MiddleManagerId)
                                  : null
            })
            .ToList();

        _db.EvaluationSteps.AddRange(steps);
        EvaluationAuditHelper.AddLog(_db, evaluation.Id, userId, EvaluationAuditActions.EvaluationCreated);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Evaluation {EvalId} created by user {UserId} (template={TemplateId}, period={PeriodId})",
            evaluation.Id, userId, dto.TemplateId, dto.PeriodId);

        var dtoResult = await GetEvaluationDetailsAsync(evaluation.Id, userId, userRoles, cancellationToken);
        return ServiceResult<EvaluationDto>.Ok(dtoResult!);
    }

    public async Task<ServiceResult<EvaluationDto>> GetEvaluationAsync(int id, int userId, List<string> userRoles, CancellationToken cancellationToken)
    {
        var evaluation = await LoadEvaluationGraphAsync(id, trackChanges: true, cancellationToken);
        if (evaluation == null)
            return ServiceResult<EvaluationDto>.NotFound("Not found");

        await TryRepairWorkflowStepsAsync(evaluation, cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var (reportingLine, hrAssignment) = await GetActiveApproverAssignmentsAsync(
            evaluation.EvaluateeId, today, cancellationToken);

        if (!CanAccessEvaluationWithAssignments(userId, userRoles, evaluation, reportingLine, hrAssignment))
            return ServiceResult<EvaluationDto>.Forbidden();

        var dto = MapToDto(evaluation, userId, userRoles);
        // Reuse already-fetched assignments instead of querying again
        var caps = await GetScoringCapabilitiesAsync(
            evaluation, userId, userRoles, reportingLine, hrAssignment, cancellationToken);
        dto.CanScoreAsMiddleManager = caps.CanScoreAsMiddleManager;
        dto.CanScoreAsHr = caps.CanScoreAsHr;
        dto.CanScoreAsSeniorManager = caps.CanScoreAsSeniorManager;
        dto.AllowDualHrQlttScoring = caps.AllowDualHrQlttEdit;
        dto.AllowDualHrSmScoring = caps.AllowDualHrSmEdit;
        return ServiceResult<EvaluationDto>.Ok(dto);
    }

    public async Task<ServiceResult<EvaluationWorkflowDto>> GetEvaluationWorkflowAsync(
        int id,
        int userId,
        List<string> userRoles,
        CancellationToken cancellationToken)
    {
        var evaluation = await _db.Evaluations
            .Include(e => e.Evaluatee)
            .Include(e => e.Template)
            .Include(e => e.Period)
            .Include(e => e.Steps)
            .ThenInclude(s => s.WorkflowStep)
            .Include(e => e.Steps)
            .ThenInclude(s => s.Assignee)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        if (evaluation == null)
            return ServiceResult<EvaluationWorkflowDto>.NotFound("Not found");

        var today = DateOnly.FromDateTime(DateTime.Today);
        var (reportingLine, hrAssignment) = await GetActiveApproverAssignmentsAsync(
            evaluation.EvaluateeId, today, cancellationToken);

        if (!userRoles.Contains(RoleConstants.Admin)
            && !CanAccessEvaluationWithAssignments(userId, userRoles, evaluation, reportingLine, hrAssignment))
            return ServiceResult<EvaluationWorkflowDto>.Forbidden();

        await TryRepairWorkflowStepsAsync(evaluation, cancellationToken);

        var approvers = await ResolveStepApproverUsersAsync(
            evaluation.Evaluatee, reportingLine, hrAssignment, cancellationToken);
        var orderedSteps = EvaluationWorkflowHelper.OrderSteps(evaluation.Steps);
        var scoringCaps = await GetScoringCapabilitiesAsync(
            evaluation, userId, userRoles, reportingLine, hrAssignment, cancellationToken);

        var parallelCurrentStepIds = new HashSet<int>();
        if (scoringCaps.AllowDualHrQlttEdit)
        {
            var qltt = EvaluationWorkflowHelper.GetStepByRole(orderedSteps, RoleConstants.MiddleManager);
            var hr = EvaluationWorkflowHelper.GetStepByRole(orderedSteps, RoleConstants.HR);
            if (qltt != null && EvaluationWorkflowHelper.StepNeedsActorWork(qltt))
                parallelCurrentStepIds.Add(qltt.Id);
            if (hr != null && EvaluationWorkflowHelper.StepNeedsActorWork(hr))
                parallelCurrentStepIds.Add(hr.Id);
        }

        if (scoringCaps.AllowDualHrSmEdit)
        {
            var hr = EvaluationWorkflowHelper.GetStepByRole(orderedSteps, RoleConstants.HR);
            var sm = EvaluationWorkflowHelper.GetStepByRole(orderedSteps, RoleConstants.SeniorManager);
            if (hr != null && EvaluationWorkflowHelper.StepNeedsActorWork(hr))
                parallelCurrentStepIds.Add(hr.Id);
            if (sm != null && EvaluationWorkflowHelper.StepNeedsActorWork(sm))
                parallelCurrentStepIds.Add(sm.Id);
        }

        var currentStepEntity = parallelCurrentStepIds.Count > 0
            ? EvaluationWorkflowHelper.GetStepByRole(orderedSteps, RoleConstants.MiddleManager)
                ?? EvaluationWorkflowHelper.GetStepByRole(orderedSteps, RoleConstants.HR)
            : EvaluationWorkflowHelper.GetEffectiveActionStep(orderedSteps);

        EvaluationCurrentStepDto? currentStep = null;
        if (evaluation.Status != EvaluationStatusConstants.Completed && currentStepEntity != null)
        {
            var (name, code) = EvaluationDisplayHelper.ResolveAssigneeDisplay(currentStepEntity, approvers);
            var role = currentStepEntity.WorkflowStep?.AssignedRole ?? string.Empty;
            var parallelLabel = parallelCurrentStepIds.Count switch
            {
                > 1 when scoringCaps.AllowDualHrQlttEdit && scoringCaps.AllowDualHrSmEdit => "QLTT & HR & QLCC (song song)",
                > 1 when scoringCaps.AllowDualHrQlttEdit => "QLTT chấm điểm & HR đánh giá (song song)",
                > 1 when scoringCaps.AllowDualHrSmEdit => "HR đánh giá & QLCC phê duyệt (song song)",
                _ => currentStepEntity.StepName
            };
            currentStep = new EvaluationCurrentStepDto
            {
                StepName = parallelLabel,
                AssignedRole = role,
                AssignedRoleLabel = EvaluationDisplayHelper.RoleLabel(role),
                AssigneeName = name,
                AssigneeCode = code,
                Status = currentStepEntity.Status,
                StatusLabel = EvaluationDisplayHelper.StepActionLabel(currentStepEntity.Status)
            };
        }

        var auditLogs = await _db.AuditLogs
            .AsNoTracking()
            .Include(a => a.Actor)
            .Where(a => a.EvaluationId == id)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync(cancellationToken);

        var actions = EvaluationAuditHelper.BuildMergedTimeline(auditLogs, evaluation, approvers);

        return ServiceResult<EvaluationWorkflowDto>.Ok(new EvaluationWorkflowDto
        {
            EvaluationId = evaluation.Id,
            EvaluateeName = evaluation.Evaluatee.FullName,
            EvaluateeCode = evaluation.Evaluatee.EmployeeCode,
            PeriodName = evaluation.Period.Name,
            TemplateName = evaluation.Template.Name,
            EvaluationStatus = evaluation.Status,
            EvaluationStatusLabel = EvaluationDisplayHelper.EvaluationStatusLabel(evaluation.Status),
            CurrentStep = currentStep,
            Actions = actions
        });
    }

    public async Task<VoidResult> RejectEvaluationAsync(
        int id,
        string? reason,
        int userId,
        List<string> userRoles,
        CancellationToken cancellationToken)
    {
        var evaluation = await _db.Evaluations
            .IncludeStepsWithScores()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        if (evaluation == null)
            return VoidResult.NotFound("Not found");

        if (evaluation.Status == EvaluationStatusConstants.Completed)
            return VoidResult.Fail("Phiếu đã hoàn tất, không thể trả về.");

        var (adminDenied, adminMessage) = DenyIfAdminOnlyWrite(userRoles);
        if (adminDenied)
            return VoidResult.Fail(adminMessage!);

        if (!await CanAccessEvaluationAsync(userId, userRoles, evaluation, cancellationToken))
            return VoidResult.Forbidden();

        var actorRoles = WorkflowActorRoles(userRoles);
        var orderedSteps = EvaluationWorkflowHelper.OrderSteps(evaluation.Steps);

        var activeStep = EvaluationWorkflowHelper.GetCurrentActionableStep(orderedSteps);

        if (activeStep?.WorkflowStep == null)
            return VoidResult.Fail("Không xác định được bước hiện tại.");

        if (!activeStep.WorkflowStep.CanReject)
            return VoidResult.Fail("Bước hiện tại không được phép trả về.");

        if (!actorRoles.Contains(activeStep.WorkflowStep.AssignedRole))
            return VoidResult.Fail("Bạn không có quyền trả về phiếu tại bước này.");

        var activeOrder = activeStep.WorkflowStep.StepOrder;
        var previousStep = orderedSteps.LastOrDefault(s =>
            (s.WorkflowStep?.StepOrder ?? s.StepOrder) < activeOrder);

        if (previousStep == null)
            return VoidResult.Fail("Không thể trả về — đây là bước đầu tiên trong quy trình.");

        if (string.IsNullOrWhiteSpace(reason))
            return VoidResult.Fail("Vui lòng nhập lý do trả về.");

        activeStep.Status = EvaluationStatusConstants.Rejected;
        activeStep.CompletedAt = DateTime.UtcNow;
        activeStep.AssigneeId ??= userId;
        activeStep.RejectReason = reason.Trim();

        previousStep.Status = EvaluationStatusConstants.Pending;
        previousStep.CompletedAt = null;

        evaluation.Status = EvaluationStatusConstants.InProgress;
        evaluation.TotalScore = null;

        EvaluationAuditHelper.AddLog(_db, id, userId, EvaluationAuditActions.StepRejected, new EvaluationAuditPayload
        {
            StepName = activeStep.StepName,
            AssignedRole = activeStep.WorkflowStep.AssignedRole,
            RejectReason = reason.Trim(),
            TargetStepName = previousStep.StepName,
            TargetRole = previousStep.WorkflowStep?.AssignedRole
        });

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Evaluation {EvalId} rejected at step '{StepName}' by user {UserId}",
            id, activeStep.StepName, userId);

        return VoidResult.Ok();
    }

    public async Task<VoidResult> SubmitScoresAsync(int id, List<SubmitScoreDto> scores, int userId, List<string> userRoles, CancellationToken cancellationToken)
    {
        var evaluation = await _db.Evaluations
            .IncludeStepsWithScores()
            .Include(e => e.FormFieldValues)
            .IncludeTemplateWithSections()
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        if (evaluation == null)
            return VoidResult.NotFound("Not found");

        var (adminDenied, adminMessage) = DenyIfAdminOnlyWrite(userRoles);
        if (adminDenied)
            return VoidResult.Fail(adminMessage!);

        if (!await CanSubmitScoresAsync(userId, userRoles, evaluation, cancellationToken))
            return VoidResult.Forbidden();

        await TryRepairWorkflowStepsAsync(evaluation, cancellationToken);

        var scoringCaps = await GetScoringCapabilitiesAsync(evaluation, userId, userRoles, cancellationToken);

        if (EvaluationWorkflowHelper.TryGetDualHrQlttSteps(
                evaluation.Steps, scoringCaps.CanScoreAsMiddleManager, scoringCaps.CanScoreAsHr,
                out var qlttStep, out var hrStep))
        {
            var split = SplitScoresByEvaluatorRole(evaluation, scores);
            var qlttScores = split[RoleConstants.MiddleManager];
            var hrScores = split[RoleConstants.HR];

            var qlttValidation = ValidateSubmissionContent(evaluation, qlttStep!, qlttScores);
            if (qlttValidation != null)
                return VoidResult.Fail(qlttValidation);

            var hrValidation = ValidateSubmissionContent(evaluation, hrStep!, hrScores);
            if (hrValidation != null)
                return VoidResult.Fail(hrValidation);

            UpsertScores(qlttStep!, qlttScores, id);
            UpsertScores(hrStep!, hrScores, id);
            CompleteStep(qlttStep!, userId);
            CompleteStep(hrStep!, userId);
            LogStepSubmitted(evaluation.Id, userId, qlttStep!);
            LogStepSubmitted(evaluation.Id, userId, hrStep!);

            if (evaluation.Status == EvaluationStatusConstants.Draft)
                evaluation.Status = EvaluationStatusConstants.InProgress;

            await _db.SaveChangesAsync(cancellationToken);
            return VoidResult.Ok();
        }

        if (EvaluationWorkflowHelper.TryGetDualHrSmSteps(
                evaluation.Steps, scoringCaps.CanScoreAsHr, scoringCaps.CanScoreAsSeniorManager,
                out var hrStepParallel, out var smStepParallel))
        {
            var splitSm = SplitScoresByEvaluatorRole(evaluation, scores);
            var hrScoresParallel = splitSm[RoleConstants.HR];

            var hrValidationParallel = ValidateSubmissionContent(evaluation, hrStepParallel!, hrScoresParallel);
            if (hrValidationParallel != null)
                return VoidResult.Fail(hrValidationParallel);

            var smValidationParallel = ValidateSubmissionContent(evaluation, smStepParallel!, Array.Empty<SubmitScoreDto>());
            if (smValidationParallel != null)
                return VoidResult.Fail(smValidationParallel);

            UpsertScores(hrStepParallel!, hrScoresParallel, id);
            CompleteStep(hrStepParallel!, userId);
            LogStepSubmitted(evaluation.Id, userId, hrStepParallel!);

            var totalScore = ComputePipelineTotalScore(evaluation);
            CompleteEvaluationWithTotal(evaluation, smStepParallel!, userId, totalScore);

            await _db.SaveChangesAsync(cancellationToken);
            return VoidResult.Ok();
        }

        // Phiếu QL cấp trung: user vừa QLTT vừa QLCC — chấm QLTT + duyệt QLCC trong 1 lần nộp.
        if (EvaluationWorkflowHelper.TryGetDualQlttQlccSteps(
                evaluation.Steps, scoringCaps.CanScoreAsMiddleManager, scoringCaps.CanScoreAsSeniorManager,
                out var qlttDualStep, out var qlccDualStep))
        {
            var split = SplitScoresByEvaluatorRole(evaluation, scores);
            var qlttScores = split[RoleConstants.MiddleManager];

            var qlttValidation = ValidateSubmissionContent(evaluation, qlttDualStep!, qlttScores);
            if (qlttValidation != null)
                return VoidResult.Fail(qlttValidation);

            var qlccValidation = ValidateSubmissionContent(evaluation, qlccDualStep!, Array.Empty<SubmitScoreDto>());
            if (qlccValidation != null)
                return VoidResult.Fail(qlccValidation);

            UpsertScores(qlttDualStep!, qlttScores, id);
            CompleteStep(qlttDualStep!, userId);
            LogStepSubmitted(evaluation.Id, userId, qlttDualStep!);

            var totalScore = ComputePipelineTotalScore(evaluation);
            CompleteEvaluationWithTotal(evaluation, qlccDualStep!, userId, totalScore);

            await _db.SaveChangesAsync(cancellationToken);
            return VoidResult.Ok();
        }

        var (step, stepError) = ResolveActiveStepForRoles(evaluation, userId, userRoles, scoringCaps);
        if (step == null)
            return VoidResult.Fail(stepError!);

        var validationError = ValidateSubmissionContent(evaluation, step, scores);
        if (validationError != null)
            return VoidResult.Fail(validationError);

        if (string.Equals(step.WorkflowStep.AssignedRole, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase))
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var (reportingLine, hrAssignment) = await GetActiveApproverAssignmentsAsync(evaluation.EvaluateeId, today, cancellationToken);
            var approverError = BuildRequiredApproverError(
                evaluation.Template, reportingLine, hrAssignment, forSubmit: true, requireQlttAndHrAlways: false);
            if (approverError != null)
                return VoidResult.Fail(approverError);
        }

        if (step.AssigneeId == null)
            step.AssigneeId = userId;

        UpsertScores(step, scores, id);

        step.Status = EvaluationStatusConstants.Completed;
        step.CompletedAt = DateTime.UtcNow;
        LogStepSubmitted(evaluation.Id, userId, step);

        EvaluationWorkflowHelper.ReopenNextStepAfterCompletion(evaluation, step, _db);

        if (evaluation.Status == EvaluationStatusConstants.Draft)
            evaluation.Status = EvaluationStatusConstants.InProgress;

        await _db.SaveChangesAsync(cancellationToken);
        return VoidResult.Ok();
    }

    public async Task<VoidResult> SaveScoresDraftAsync(int id, List<SubmitScoreDto> scores, int userId, List<string> userRoles, CancellationToken cancellationToken)
    {
        var evaluation = await _db.Evaluations
            .IncludeStepsWithScores()
            .Include(e => e.Template)
            .ThenInclude(t => t.Sections)
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        if (evaluation == null)
            return VoidResult.NotFound("Not found");

        var (adminDenied, adminMessage) = DenyIfAdminOnlyWrite(userRoles);
        if (adminDenied)
            return VoidResult.Fail(adminMessage!);

        if (!await CanSubmitScoresAsync(userId, userRoles, evaluation, cancellationToken))
            return VoidResult.Forbidden();

        await TryRepairWorkflowStepsAsync(evaluation, cancellationToken);

        var scoringCaps = await GetScoringCapabilitiesAsync(evaluation, userId, userRoles, cancellationToken);

        if (EvaluationWorkflowHelper.TryGetDualHrQlttStepsForDraft(
                evaluation.Steps, scoringCaps.CanScoreAsMiddleManager, scoringCaps.CanScoreAsHr,
                out var qlttDraft, out var hrDraft))
        {
            var split = SplitScoresByEvaluatorRole(evaluation, scores);
            if (qlttDraft != null && EvaluationWorkflowHelper.StepNeedsActorWork(qlttDraft))
            {
                qlttDraft.AssigneeId ??= userId;
                UpsertScores(qlttDraft, split[RoleConstants.MiddleManager], id);
            }

            if (hrDraft != null && EvaluationWorkflowHelper.StepNeedsActorWork(hrDraft))
            {
                hrDraft.AssigneeId ??= userId;
                UpsertScores(hrDraft, split[RoleConstants.HR], id);
            }

            await _db.SaveChangesAsync(cancellationToken);
            return VoidResult.Ok();
        }

        if (EvaluationWorkflowHelper.TryGetDualHrSmStepsForDraft(
                evaluation.Steps, scoringCaps.CanScoreAsHr, scoringCaps.CanScoreAsSeniorManager,
                out var hrDraftSm, out _))
        {
            var splitSmDraft = SplitScoresByEvaluatorRole(evaluation, scores);
            if (hrDraftSm != null && EvaluationWorkflowHelper.StepNeedsActorWork(hrDraftSm))
            {
                hrDraftSm.AssigneeId ??= userId;
                UpsertScores(hrDraftSm, splitSmDraft[RoleConstants.HR], id);
            }

            await _db.SaveChangesAsync(cancellationToken);
            return VoidResult.Ok();
        }

        // Phiếu QL cấp trung: user vừa QLTT vừa QLCC — lưu nháp điểm cột QLTT.
        if (EvaluationWorkflowHelper.TryGetDualQlttQlccStepsForDraft(
                evaluation.Steps, scoringCaps.CanScoreAsMiddleManager, scoringCaps.CanScoreAsSeniorManager,
                out var qlttDualDraft, out _))
        {
            var splitQlttDraft = SplitScoresByEvaluatorRole(evaluation, scores);
            if (qlttDualDraft != null && EvaluationWorkflowHelper.StepNeedsActorWork(qlttDualDraft))
            {
                qlttDualDraft.AssigneeId ??= userId;
                UpsertScores(qlttDualDraft, splitQlttDraft[RoleConstants.MiddleManager], id);
            }

            await _db.SaveChangesAsync(cancellationToken);
            return VoidResult.Ok();
        }

        var (step, stepError) = ResolveActiveStepForRoles(evaluation, userId, userRoles, scoringCaps);
        if (step == null)
            return VoidResult.Fail(stepError!);

        if (step.AssigneeId == null)
            step.AssigneeId = userId;

        UpsertScores(step, scores, id);

        // Chỉ lưu điểm, KHÔNG đánh dấu step completed
        await _db.SaveChangesAsync(cancellationToken);
        return VoidResult.Ok();
    }

    public async Task<VoidResult> SubmitFreeTextAsync(int id, List<SubmitFreeTextDto> fields, int userId, List<string> userRoles, CancellationToken cancellationToken)
    {
        var evaluation = await _db.Evaluations
            .IncludeTemplateWithSections()
            .Include(e => e.FormFieldValues)
            .Include(e => e.Steps)
            .ThenInclude(s => s.WorkflowStep)
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        if (evaluation == null)
            return VoidResult.NotFound("Not found");

        var (adminDenied, adminMessage) = DenyIfAdminOnlyWrite(userRoles);
        if (adminDenied)
            return VoidResult.Fail(adminMessage!);

        if (!await CanSubmitScoresAsync(userId, userRoles, evaluation, cancellationToken))
            return VoidResult.Forbidden();

        if (evaluation.Status == EvaluationStatusConstants.Completed)
            return VoidResult.Fail("Evaluation is completed");

        var scoringCaps = await GetScoringCapabilitiesAsync(evaluation, userId, userRoles, cancellationToken);

        var (editableRoles, rolesError) = BuildEditableRolesForDraft(evaluation, userId, userRoles, scoringCaps);
        if (rolesError != null)
            return VoidResult.Fail(rolesError);

        var allFields = evaluation.Template.Sections
            .Where(s => s.SectionType == "freetext")
            .SelectMany(s => s.FormFields)
            .ToDictionary(f => f.Id, f => f);

        foreach (var fieldDto in fields)
        {
            if (!allFields.TryGetValue(fieldDto.FormFieldId, out var formField))
                return VoidResult.Fail($"Form field {fieldDto.FormFieldId} is invalid for this evaluation.");

            if (!editableRoles.Contains(formField.AssignedRole))
                return VoidResult.Fail($"Bạn không có quyền cập nhật trường '{formField.Label}'.");

            var existingValue = evaluation.FormFieldValues.FirstOrDefault(v => v.FormFieldId == fieldDto.FormFieldId);
            if (existingValue == null)
            {
                evaluation.FormFieldValues.Add(new EvaluationFormFieldValue
                {
                    EvaluationId = id,
                    FormFieldId = fieldDto.FormFieldId,
                    Value = fieldDto.Value,
                    UpdatedByUserId = userId,
                    UpdatedAt = DateTime.UtcNow
                });
            }
            else
            {
                existingValue.Value = fieldDto.Value;
                existingValue.UpdatedByUserId = userId;
                existingValue.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return VoidResult.Ok();
    }

    public async Task<ServiceResult<decimal?>> CalculateTotalScoreAsync(int id, int userId, List<string> userRoles, CancellationToken cancellationToken)
    {
        var (adminDenied, adminMessage) = DenyIfAdminOnlyWrite(userRoles);
        if (adminDenied)
            return ServiceResult<decimal?>.Fail(adminMessage!);

        var evaluation = await _db.Evaluations
            .Include(e => e.FormFieldValues)
            .IncludeTemplateWithSections()
            .IncludeStepsWithScores()
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        if (evaluation == null)
            return ServiceResult<decimal?>.NotFound("Not found");

        if (!await IsUserRelatedToEvaluation(userId, userRoles, evaluation, cancellationToken))
            return ServiceResult<decimal?>.Forbidden();

        var scoringCaps = await GetScoringCapabilitiesAsync(evaluation, userId, userRoles, cancellationToken);
        if (!scoringCaps.CanScoreAsSeniorManager)
        {
            if (TemplateRequiresQlccApprovalGrant(evaluation.Template)
                && !userRoles.Contains(RoleConstants.Admin))
                return ServiceResult<decimal?>.Fail("Bạn chưa được cấp quyền QLCC phê duyệt mẫu phiếu này.");

            return ServiceResult<decimal?>.Forbidden();
        }

        var seniorManagerStep = evaluation.Steps
            .FirstOrDefault(s => s.WorkflowStep.AssignedRole == RoleConstants.SeniorManager);

        if (seniorManagerStep == null)
            return ServiceResult<decimal?>.Fail("Không tìm thấy bước QLCC trong quy trình đánh giá.");

        var smValidation = ValidateSubmissionContent(evaluation, seniorManagerStep, Array.Empty<SubmitScoreDto>());
        if (smValidation != null)
            return ServiceResult<decimal?>.Fail(smValidation);

        var totalScore = ComputePipelineTotalScore(evaluation);
        CompleteEvaluationWithTotal(evaluation, seniorManagerStep, userId, totalScore);

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Evaluation {EvalId} completed with total score {TotalScore} by user {UserId}",
            id, totalScore, userId);

        return ServiceResult<decimal?>.Ok(totalScore);
    }

    public async Task<bool> DeleteEvaluationAsync(int id, int userId, List<string> userRoles, CancellationToken cancellationToken)
    {
        if (!userRoles.Contains(RoleConstants.Admin))
            return false;

        var evaluation = await _db.Evaluations
            .Include(e => e.Steps)
            .ThenInclude(s => s.CriteriaScores)
            .Include(e => e.FormFieldValues)
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        if (evaluation == null)
            return false;

        // Delete nested data first
        foreach (var step in evaluation.Steps)
        {
            _db.CriteriaScores.RemoveRange(step.CriteriaScores);
        }
        _db.EvaluationSteps.RemoveRange(evaluation.Steps);
        _db.EvaluationFormFieldValues.RemoveRange(evaluation.FormFieldValues);
        
        _db.Evaluations.Remove(evaluation);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Evaluation {EvalId} deleted by admin {UserId}", id, userId);

        return true;
    }

    public async Task<ServiceResult<EvaluationDto>> GetMyEvaluationAsync(int periodId, int templateId, int userId, CancellationToken cancellationToken)
    {
        var evaluation = await _db.Evaluations
            .FirstOrDefaultAsync(e => e.EvaluateeId == userId && e.PeriodId == periodId && e.TemplateId == templateId, cancellationToken);

        if (evaluation == null)
            return ServiceResult<EvaluationDto>.NotFound("Không tìm thấy phiếu đánh giá nào cho kỳ và mẫu này.");

        var userRoles = await _userService.GetUserRolesAsync(userId, cancellationToken);
        var dto = await GetEvaluationDetailsAsync(evaluation.Id, userId, userRoles, cancellationToken);
        return ServiceResult<EvaluationDto>.Ok(dto!);
    }

    private void ClearTemplatesCache()
    {
        _cache.Remove("templates:" + RoleConstants.Admin);
        _cache.Remove("templates:" + RoleConstants.HR);
        _cache.Remove("templates:" + RoleConstants.Employee);
        _cache.Remove("templates:" + RoleConstants.MiddleManager);
        _cache.Remove("templates:" + RoleConstants.SeniorManager);
        _cache.Remove("templates:" + string.Join(',', new[] { RoleConstants.HR, RoleConstants.Admin }.OrderBy(r => r)));
    }

    public async Task<List<AdminFormTemplateDto>> GetAdminTemplatesAsync(CancellationToken cancellationToken)
    {
        return await _db.FormTemplates
            .AsNoTracking()
            .Include(t => t.Workflow)
            .Select(t => new AdminFormTemplateDto
            {
                Id = t.Id,
                Name = t.Name,
                TargetRole = t.TargetRole,
                WorkflowId = t.WorkflowId,
                WorkflowName = t.Workflow != null ? t.Workflow.Name : null,
                RequiresDirectMgr = t.RequiresDirectMgr,
                RequiresHr = t.RequiresHr,
                RequiresSeniorMgr = t.RequiresSeniorMgr,
                IsActive = t.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminFormTemplateDto?> GetAdminTemplateDetailsAsync(int id, CancellationToken cancellationToken)
    {
        var template = await _db.FormTemplates
            .AsNoTracking()
            .Include(t => t.Workflow)
            .Include(t => t.Sections)
            .ThenInclude(s => s.Criteria)
            .Include(t => t.Sections)
            .ThenInclude(s => s.FormFields)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (template == null)
            return null;

        return new AdminFormTemplateDto
        {
            Id = template.Id,
            Name = template.Name,
            TargetRole = template.TargetRole,
            WorkflowId = template.WorkflowId,
            WorkflowName = template.Workflow != null ? template.Workflow.Name : null,
            RequiresDirectMgr = template.RequiresDirectMgr,
            RequiresHr = template.RequiresHr,
            RequiresSeniorMgr = template.RequiresSeniorMgr,
            IsActive = template.IsActive,
            Sections = template.Sections
                .OrderBy(s => s.DisplayOrder)
                .Select(s => new AdminFormSectionDto
                {
                    Id = s.Id,
                    SectionName = s.SectionName,
                    SectionType = s.SectionType,
                    EvaluatedBy = s.EvaluatedBy,
                    Weight = s.Weight,
                    DisplayOrder = s.DisplayOrder,
                    Criteria = s.Criteria
                        .OrderBy(c => c.DisplayOrder)
                        .Select(c => new AdminCriterionDto
                        {
                            Id = c.Id,
                            Name = c.Name,
                            Description = c.Description,
                            MaxScore = c.MaxScore,
                            Weight = c.Weight,
                            DisplayOrder = c.DisplayOrder
                        })
                        .ToList(),
                    FormFields = BuildFormFieldTree(s.FormFields)
                })
                .ToList()
        };
    }

    private static List<AdminFormFieldDto> BuildFormFieldTree(ICollection<FormField> allFields)
    {
        var fieldDtos = allFields
            .OrderBy(f => f.DisplayOrder)
            .Select(f => new AdminFormFieldDto
            {
                Id = f.Id,
                ParentFieldId = f.ParentFieldId,
                Label = f.Label,
                FieldType = f.FieldType,
                AssignedRole = f.AssignedRole,
                DisplayOrder = f.DisplayOrder,
                IsRequired = f.IsRequired
            })
            .ToList();

        var lookup = fieldDtos.ToLookup(f => f.ParentFieldId ?? 0);
        foreach (var dto in fieldDtos)
        {
            dto.Children = lookup[dto.Id].OrderBy(c => c.DisplayOrder).ToList();
        }

        return fieldDtos.Where(f => f.ParentFieldId == null).OrderBy(f => f.DisplayOrder).ToList();
    }

    public async Task<List<WorkflowTemplateDto>> GetWorkflowTemplatesAsync(CancellationToken cancellationToken)
    {
        return await _db.WorkflowTemplates
            .AsNoTracking()
            .Where(w => w.IsActive)
            .Select(w => new WorkflowTemplateDto
            {
                Id = w.Id,
                Name = w.Name,
                TargetRole = w.TargetRole
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<VoidResult> DeleteAdminTemplateAsync(int id, CancellationToken cancellationToken)
    {
        var template = await _db.FormTemplates.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (template == null)
            return VoidResult.NotFound("Không tìm thấy biểu mẫu.");

        var hasEvaluations = await _db.Evaluations.AnyAsync(e => e.TemplateId == id, cancellationToken);
        if (hasEvaluations)
        {
            template.IsActive = false;
            await _db.SaveChangesAsync(cancellationToken);
            ClearTemplatesCache();
            return new VoidResult { IsSuccess = true, ErrorMessage = "Biểu mẫu đã được chuyển sang trạng thái Vô hiệu hóa do có phiếu đánh giá đang sử dụng." };
        }

        var sections = await _db.FormSections
            .Include(s => s.Criteria)
            .Include(s => s.FormFields)
            .Where(s => s.TemplateId == id)
            .ToListAsync(cancellationToken);

        foreach (var s in sections)
        {
            _db.Criteria.RemoveRange(s.Criteria);
            _db.FormFields.RemoveRange(s.FormFields);
        }
        _db.FormSections.RemoveRange(sections);
        _db.FormTemplates.Remove(template);

        await _db.SaveChangesAsync(cancellationToken);
        ClearTemplatesCache();
        return new VoidResult { IsSuccess = true, ErrorMessage = "Đã xóa hoàn toàn biểu mẫu thành công." };
    }

    public async Task<ServiceResult<int>> SaveAdminTemplateAsync(AdminFormTemplateDto dto, CancellationToken cancellationToken)
    {
        if (dto.Sections == null || !dto.Sections.Any())
        {
            return ServiceResult<int>.Fail("Biểu mẫu phải có ít nhất một phần đánh giá (Section).");
        }

        var totalSectionWeight = dto.Sections.Sum(s => s.Weight);
        if (totalSectionWeight != 100.00m)
        {
            return ServiceResult<int>.Fail("Tổng trọng số của các phần đánh giá (Sections) phải bằng 100%.");
        }

        foreach (var section in dto.Sections)
        {
            if (section.SectionType == "criteria")
            {
                if (section.Criteria == null || !section.Criteria.Any())
                {
                    return ServiceResult<int>.Fail($"Phần đánh giá '{section.SectionName}' phải có ít nhất một tiêu chí.");
                }

                var totalCriteriaWeight = section.Criteria.Sum(c => c.Weight);
                if (totalCriteriaWeight != 100.00m)
                {
                    return ServiceResult<int>.Fail($"Tổng trọng số của các tiêu chí trong phần '{section.SectionName}' phải bằng 100%.");
                }
            }
        }

        var workflowExists = await _db.WorkflowTemplates.AnyAsync(w => w.Id == dto.WorkflowId, cancellationToken);
        if (!workflowExists)
        {
            return ServiceResult<int>.Fail("Quy trình phê duyệt (Workflow) không tồn tại.");
        }

        FormTemplate? template;
        if (dto.Id == 0)
        {
            template = new FormTemplate
            {
                Name = dto.Name,
                TargetRole = dto.TargetRole,
                WorkflowId = dto.WorkflowId,
                RequiresDirectMgr = dto.RequiresDirectMgr,
                RequiresHr = dto.RequiresHr,
                RequiresSeniorMgr = dto.RequiresSeniorMgr,
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var sDto in dto.Sections)
            {
                var section = new FormSection
                {
                    SectionName = sDto.SectionName,
                    SectionType = sDto.SectionType,
                    EvaluatedBy = sDto.EvaluatedBy,
                    Weight = sDto.Weight,
                    DisplayOrder = sDto.DisplayOrder
                };

                if (sDto.SectionType == "criteria")
                {
                    foreach (var cDto in sDto.Criteria)
                    {
                        section.Criteria.Add(new Criterion
                        {
                            Name = cDto.Name,
                            Description = cDto.Description,
                            MaxScore = cDto.MaxScore,
                            Weight = cDto.Weight,
                            DisplayOrder = cDto.DisplayOrder
                        });
                    }
                }
                else if (sDto.SectionType == "freetext")
                {
                    if (sDto.FormFields.Any())
                    {
                        AddFormFieldsToSection(section, sDto.FormFields, sDto.EvaluatedBy);
                    }
                    else
                    {
                        section.FormFields.Add(new FormField
                        {
                            Label = sDto.SectionName,
                            FieldType = "textarea",
                            AssignedRole = sDto.EvaluatedBy,
                            DisplayOrder = 1,
                            IsRequired = false
                        });
                    }
                }

                template.Sections.Add(section);
            }

            _db.FormTemplates.Add(template);
        }
        else
        {
            template = await _db.FormTemplates
                .Include(t => t.Sections)
                .ThenInclude(s => s.Criteria)
                .Include(t => t.Sections)
                .ThenInclude(s => s.FormFields)
                .FirstOrDefaultAsync(t => t.Id == dto.Id, cancellationToken);

            if (template == null)
                return ServiceResult<int>.NotFound("Không tìm thấy biểu mẫu cần cập nhật.");

            var hasEvaluations = await _db.Evaluations.AsNoTracking().AnyAsync(e => e.TemplateId == dto.Id, cancellationToken);
            if (hasEvaluations)
            {
                return ServiceResult<int>.Fail("Biểu mẫu đã có phiếu đánh giá được tạo, không thể chỉnh sửa.");
            }

            template.Name = dto.Name;
            template.TargetRole = dto.TargetRole;
            template.WorkflowId = dto.WorkflowId;
            template.RequiresDirectMgr = dto.RequiresDirectMgr;
            template.RequiresHr = dto.RequiresHr;
            template.RequiresSeniorMgr = dto.RequiresSeniorMgr;
            template.IsActive = dto.IsActive;

            var incomingSectionIds = dto.Sections.Select(s => s.Id).Where(id => id > 0).ToList();
            var sectionsToRemove = template.Sections.Where(s => !incomingSectionIds.Contains(s.Id)).ToList();

            foreach (var sToRemove in sectionsToRemove)
            {
                _db.Criteria.RemoveRange(sToRemove.Criteria);
                _db.FormFields.RemoveRange(sToRemove.FormFields);
                _db.FormSections.Remove(sToRemove);
            }

            foreach (var sDto in dto.Sections)
            {
                if (sDto.Id == 0)
                {
                    var newSec = new FormSection
                    {
                        SectionName = sDto.SectionName,
                        SectionType = sDto.SectionType,
                        EvaluatedBy = sDto.EvaluatedBy,
                        Weight = sDto.Weight,
                        DisplayOrder = sDto.DisplayOrder
                    };

                    if (sDto.SectionType == "criteria")
                    {
                        foreach (var cDto in sDto.Criteria)
                        {
                            newSec.Criteria.Add(new Criterion
                            {
                                Name = cDto.Name,
                                Description = cDto.Description,
                                MaxScore = cDto.MaxScore,
                                Weight = cDto.Weight,
                                DisplayOrder = cDto.DisplayOrder
                            });
                        }
                    }
                    else if (sDto.SectionType == "freetext")
                    {
                        if (sDto.FormFields.Any())
                        {
                            AddFormFieldsToSection(newSec, sDto.FormFields, sDto.EvaluatedBy);
                        }
                        else
                        {
                            newSec.FormFields.Add(new FormField
                            {
                                Label = sDto.SectionName,
                                FieldType = "textarea",
                                AssignedRole = sDto.EvaluatedBy,
                                DisplayOrder = 1,
                                IsRequired = false
                            });
                        }
                    }

                    template.Sections.Add(newSec);
                }
                else
                {
                    var existingSec = template.Sections.FirstOrDefault(s => s.Id == sDto.Id);
                    if (existingSec != null)
                    {
                        existingSec.SectionName = sDto.SectionName;
                        existingSec.SectionType = sDto.SectionType;
                        existingSec.EvaluatedBy = sDto.EvaluatedBy;
                        existingSec.Weight = sDto.Weight;
                        existingSec.DisplayOrder = sDto.DisplayOrder;

                        if (sDto.SectionType == "criteria")
                        {
                            var incomingCriterionIds = sDto.Criteria.Select(c => c.Id).Where(id => id > 0).ToList();
                            var criteriaToRemove = existingSec.Criteria.Where(c => !incomingCriterionIds.Contains(c.Id)).ToList();
                            
                            foreach (var cToRemove in criteriaToRemove)
                            {
                                _db.Criteria.Remove(cToRemove);
                            }

                            foreach (var cDto in sDto.Criteria)
                            {
                                if (cDto.Id == 0)
                                {
                                    existingSec.Criteria.Add(new Criterion
                                    {
                                        Name = cDto.Name,
                                        Description = cDto.Description,
                                        MaxScore = cDto.MaxScore,
                                        Weight = cDto.Weight,
                                        DisplayOrder = cDto.DisplayOrder
                                    });
                                }
                                else
                                {
                                    var existingCrit = existingSec.Criteria.FirstOrDefault(c => c.Id == cDto.Id);
                                    if (existingCrit != null)
                                    {
                                        existingCrit.Name = cDto.Name;
                                        existingCrit.Description = cDto.Description;
                                        existingCrit.MaxScore = cDto.MaxScore;
                                        existingCrit.Weight = cDto.Weight;
                                        existingCrit.DisplayOrder = cDto.DisplayOrder;
                                    }
                                }
                            }
                        }
                        else if (sDto.SectionType == "freetext")
                        {
                            if (sDto.FormFields.Any())
                            {
                                await SyncFormFieldsRecursiveAsync(existingSec, sDto.FormFields, null, sDto.EvaluatedBy, cancellationToken);
                            }
                            else
                            {
                                var rootFields = existingSec.FormFields.Where(f => f.ParentFieldId == null).ToList();
                                var allDescendants = new List<FormField>();
                                foreach (var rf in rootFields)
                                {
                                    CollectDescendantFields(existingSec, rf.Id, allDescendants);
                                    allDescendants.Add(rf);
                                }

                                var descendantIds = allDescendants.Select(f => f.Id).ToList();
                                var valuesToRemove = await _db.EvaluationFormFieldValues
                                    .Where(v => descendantIds.Contains(v.FormFieldId))
                                    .ToListAsync(cancellationToken);

                                _db.EvaluationFormFieldValues.RemoveRange(valuesToRemove);
                                _db.FormFields.RemoveRange(allDescendants);

                                foreach (var f in allDescendants)
                                {
                                    existingSec.FormFields.Remove(f);
                                }

                                existingSec.FormFields.Add(new FormField
                                {
                                    Label = sDto.SectionName,
                                    FieldType = "textarea",
                                    AssignedRole = sDto.EvaluatedBy,
                                    DisplayOrder = 1,
                                    IsRequired = false
                                });
                            }

                            _db.Criteria.RemoveRange(existingSec.Criteria);
                        }
                    }
                }
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        ClearTemplatesCache();
        return ServiceResult<int>.Ok(template!.Id);
    }

    /// <summary>
    /// Quyết định có nên tạo bước workflow hay không, dựa trên cấu hình RequiresDirectMgr / RequiresHr / RequiresSeniorMgr
    /// trên biểu mẫu. Bước Employee luôn được giữ.
    /// </summary>
    private static bool ShouldIncludeWorkflowStep(Models.WorkflowStep step, Models.FormTemplate template, Models.ReportingLine? reportingLine)
    {
        var role = step.AssignedRole;

        // Bước Nhân viên luôn bao gồm
        if (string.Equals(role, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase))
            return true;

        // Bước QLTT: bỏ qua nếu template không yêu cầu QLTT,
        // hoặc nếu mẫu QLCC mà không có QLTT được phân công
        if (string.Equals(role, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase))
        {
            if (!template.RequiresDirectMgr)
                return false;

            if (string.Equals(template.TargetRole, RoleConstants.SeniorManager, StringComparison.OrdinalIgnoreCase)
                && reportingLine?.MiddleManagerId is not (> 0))
                return false;

            return true;
        }

        // Bước HR: bỏ qua nếu template không yêu cầu HR
        if (string.Equals(role, RoleConstants.HR, StringComparison.OrdinalIgnoreCase))
            return template.RequiresHr;

        // Bước QLCC: bỏ qua nếu template không yêu cầu QLCC
        if (string.Equals(role, RoleConstants.SeniorManager, StringComparison.OrdinalIgnoreCase))
            return template.RequiresSeniorMgr;

        return true;
    }

    /// <summary>
    /// Recursively adds FormFields from DTO tree to a FormSection entity.
    /// </summary>
    private static void AddFormFieldsToSection(FormSection section, List<AdminFormFieldDto> fieldDtos, string defaultRole, FormField? parent = null)
    {
        foreach (var fDto in fieldDtos)
        {
            var field = new FormField
            {
                Section = section,
                ParentField = parent,
                Label = fDto.Label,
                FieldType = fDto.FieldType,
                AssignedRole = string.IsNullOrWhiteSpace(fDto.AssignedRole) ? defaultRole : fDto.AssignedRole,
                DisplayOrder = fDto.DisplayOrder,
                IsRequired = fDto.IsRequired
            };
            section.FormFields.Add(field);

            if (fDto.Children.Any())
            {
                AddFormFieldsToSection(section, fDto.Children, defaultRole, field);
            }
        }
    }

    private async Task SyncFormFieldsRecursiveAsync(
        FormSection section,
        List<AdminFormFieldDto> dtos,
        FormField? parent,
        string defaultRole,
        CancellationToken cancellationToken)
    {
        var existingChildren = section.FormFields
            .Where(f => f.ParentFieldId == parent?.Id)
            .ToList();

        var incomingIds = dtos.Where(d => d.Id > 0).Select(d => d.Id).ToList();

        var toRemove = existingChildren.Where(f => !incomingIds.Contains(f.Id)).ToList();
        if (toRemove.Any())
        {
            var allDescendantsToRemove = new List<FormField>();
            foreach (var field in toRemove)
            {
                CollectDescendantFields(section, field.Id, allDescendantsToRemove);
                allDescendantsToRemove.Add(field);
            }

            var descendantIds = allDescendantsToRemove.Select(f => f.Id).ToList();
            var valuesToRemove = await _db.EvaluationFormFieldValues
                .Where(v => descendantIds.Contains(v.FormFieldId))
                .ToListAsync(cancellationToken);

            _db.EvaluationFormFieldValues.RemoveRange(valuesToRemove);
            _db.FormFields.RemoveRange(allDescendantsToRemove);

            foreach (var f in allDescendantsToRemove)
            {
                section.FormFields.Remove(f);
            }
        }

        foreach (var dto in dtos)
        {
            FormField? field;
            if (dto.Id == 0)
            {
                field = new FormField
                {
                    Section = section,
                    ParentField = parent,
                    Label = dto.Label,
                    FieldType = dto.FieldType,
                    AssignedRole = string.IsNullOrWhiteSpace(dto.AssignedRole) ? defaultRole : dto.AssignedRole,
                    DisplayOrder = dto.DisplayOrder,
                    IsRequired = dto.IsRequired
                };
                section.FormFields.Add(field);
                await _db.SaveChangesAsync(cancellationToken);
            }
            else
            {
                field = existingChildren.FirstOrDefault(f => f.Id == dto.Id)
                        ?? await _db.FormFields.FindAsync(new object[] { dto.Id }, cancellationToken);

                if (field != null)
                {
                    field.Label = dto.Label;
                    field.FieldType = dto.FieldType;
                    field.AssignedRole = string.IsNullOrWhiteSpace(dto.AssignedRole) ? defaultRole : dto.AssignedRole;
                    field.DisplayOrder = dto.DisplayOrder;
                    field.IsRequired = dto.IsRequired;
                    field.ParentField = parent;
                }
            }

            if (dto.Children != null && field != null)
            {
                await SyncFormFieldsRecursiveAsync(section, dto.Children, field, defaultRole, cancellationToken);
            }
        }
    }

    private void CollectDescendantFields(FormSection section, int parentId, List<FormField> list)
    {
        var children = section.FormFields
            .Where(f => f.ParentFieldId == parentId)
            .ToList();

        foreach (var child in children)
        {
            CollectDescendantFields(section, child.Id, list);
            list.Add(child);
        }
    }

    public async Task<ServiceResult<int>> CloneAdminTemplateAsync(int sourceId, CancellationToken cancellationToken)
    {
        var source = await _db.FormTemplates
            .AsNoTracking()
            .Include(t => t.Sections)
            .ThenInclude(s => s.Criteria)
            .Include(t => t.Sections)
            .ThenInclude(s => s.FormFields)
            .FirstOrDefaultAsync(t => t.Id == sourceId, cancellationToken);

        if (source == null)
            return ServiceResult<int>.NotFound("Không tìm thấy biểu mẫu nguồn.");

        var clone = new FormTemplate
        {
            Name = $"{source.Name} (Bản sao)",
            TargetRole = source.TargetRole,
            WorkflowId = source.WorkflowId,
            RequiresDirectMgr = source.RequiresDirectMgr,
            RequiresHr = source.RequiresHr,
            RequiresSeniorMgr = source.RequiresSeniorMgr,
            IsActive = false, // Clone starts as inactive
            CreatedAt = DateTime.UtcNow
        };

        foreach (var srcSection in source.Sections.OrderBy(s => s.DisplayOrder))
        {
            var newSection = new FormSection
            {
                SectionName = srcSection.SectionName,
                SectionType = srcSection.SectionType,
                EvaluatedBy = srcSection.EvaluatedBy,
                Weight = srcSection.Weight,
                DisplayOrder = srcSection.DisplayOrder
            };

            if (srcSection.SectionType == "criteria")
            {
                foreach (var crit in srcSection.Criteria.OrderBy(c => c.DisplayOrder))
                {
                    newSection.Criteria.Add(new Criterion
                    {
                        Name = crit.Name,
                        Description = crit.Description,
                        MaxScore = crit.MaxScore,
                        Weight = crit.Weight,
                        DisplayOrder = crit.DisplayOrder
                    });
                }
            }
            else if (srcSection.SectionType == "freetext")
            {
                // Deep clone form fields with parent-child hierarchy
                var rootFields = srcSection.FormFields
                    .Where(f => f.ParentFieldId == null)
                    .OrderBy(f => f.DisplayOrder)
                    .ToList();

                CloneFormFieldsRecursive(srcSection.FormFields.ToList(), rootFields, newSection, null);
            }

            clone.Sections.Add(newSection);
        }

        _db.FormTemplates.Add(clone);
        await _db.SaveChangesAsync(cancellationToken);
        ClearTemplatesCache();
        return ServiceResult<int>.Ok(clone.Id);
    }

    private static void CloneFormFieldsRecursive(
        List<FormField> allSourceFields,
        List<FormField> currentLevel,
        FormSection targetSection,
        FormField? parentField)
    {
        foreach (var srcField in currentLevel)
        {
            var clonedField = new FormField
            {
                Section = targetSection,
                ParentField = parentField,
                Label = srcField.Label,
                FieldType = srcField.FieldType,
                AssignedRole = srcField.AssignedRole,
                DisplayOrder = srcField.DisplayOrder,
                IsRequired = srcField.IsRequired
            };
            targetSection.FormFields.Add(clonedField);

            var children = allSourceFields
                .Where(f => f.ParentFieldId == srcField.Id)
                .OrderBy(f => f.DisplayOrder)
                .ToList();

            if (children.Any())
            {
                CloneFormFieldsRecursive(allSourceFields, children, targetSection, clonedField);
            }
        }
    }
}
