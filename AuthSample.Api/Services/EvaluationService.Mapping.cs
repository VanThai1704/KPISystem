using AuthSample.Api.Dtos;
using AuthSample.Api.Models;

namespace AuthSample.Api.Services;

/// <summary>Map Evaluation entity → DTO cho API response.</summary>
public sealed partial class EvaluationService
{
    private static EvaluationDto MapToDto(Evaluation evaluation, int currentUserId, List<string> userRoles)
    {
        var scoreIndex = BuildCriteriaScoreIndex(evaluation);
        var fieldValues = evaluation.FormFieldValues.ToDictionary(v => v.FormFieldId, v => v.Value);

        var dto = new EvaluationDto
        {
            Id = evaluation.Id,
            EvaluateeId = evaluation.EvaluateeId,
            EvaluateeName = evaluation.Evaluatee.FullName,
            EvaluateeCode = evaluation.Evaluatee.EmployeeCode,
            EvaluateeDepartment = evaluation.Evaluatee.Department?.Name,
            EvaluateeTitle = evaluation.Evaluatee.Title,
            TemplateId = evaluation.TemplateId,
            TemplateName = evaluation.Template.Name,
            TemplateTargetRole = evaluation.Template.TargetRole,
            PeriodId = evaluation.PeriodId,
            PeriodName = evaluation.Period.Name,
            Status = evaluation.Status,
            TotalScore = evaluation.TotalScore,
            CreatedAt = evaluation.CreatedAt,
            Sections = new List<EvaluationSectionDto>(),
            Steps = evaluation.Steps.Select(s => new EvaluationStepDto
            {
                Id = s.Id,
                StepName = s.StepName,
                AssignedRole = s.WorkflowStep.AssignedRole,
                Status = s.Status,
                AssigneeId = s.AssigneeId,
                StepOrder = s.WorkflowStep?.StepOrder ?? s.StepOrder,
                CanReject = s.WorkflowStep?.CanReject ?? false,
                CompletedAt = s.CompletedAt
            }).ToList()
        };

        foreach (var section in evaluation.Template.Sections)
        {
            var sectionDto = new EvaluationSectionDto
            {
                SectionId = section.Id,
                SectionName = section.SectionName,
                SectionType = section.SectionType,
                SectionWeight = section.Weight,
                EvaluatedBy = section.EvaluatedBy,
                DisplayOrder = section.DisplayOrder,
                CriteriaScores = new List<CriterionScoreDto>(),
                FormFields = new List<FormFieldValueDto>()
            };

            foreach (var criterion in section.Criteria.OrderBy(c => c.DisplayOrder))
            {
                scoreIndex.TryGetValue(criterion.Id, out var byRole);
                byRole ??= new Dictionary<string, CriteriaScore>(StringComparer.OrdinalIgnoreCase);

                var managerEntry = GetScoreEntryByRole(byRole, RoleConstants.MiddleManager);
                var hrEntry = GetScoreEntryByRole(byRole, RoleConstants.HR);
                var seniorManagerEntry = GetScoreEntryByRole(byRole, RoleConstants.SeniorManager);

                sectionDto.CriteriaScores.Add(new CriterionScoreDto
                {
                    CriterionId = criterion.Id,
                    CriterionName = criterion.Name,
                    MaxScore = criterion.MaxScore,
                    Weight = criterion.Weight,
                    SelfScore = GetScoreByRole(byRole, RoleConstants.Employee),
                    ManagerScore = managerEntry?.Score,
                    HrScore = hrEntry?.Score,
                    SeniorManagerScore = seniorManagerEntry?.Score,
                    Comment = managerEntry?.Comment ?? hrEntry?.Comment,
                    SeniorManagerComment = seniorManagerEntry?.Comment
                });
            }

            foreach (var formField in section.FormFields.OrderBy(f => f.DisplayOrder))
            {
                fieldValues.TryGetValue(formField.Id, out var fieldValue);

                sectionDto.FormFields.Add(new FormFieldValueDto
                {
                    FormFieldId = formField.Id,
                    ParentFieldId = formField.ParentFieldId,
                    Label = formField.Label,
                    FieldType = formField.FieldType,
                    AssignedRole = formField.AssignedRole,
                    DisplayOrder = formField.DisplayOrder,
                    IsRequired = formField.IsRequired,
                    Value = fieldValue
                });
            }

            dto.Sections.Add(sectionDto);
        }

        return dto;
    }

    private static EvaluationListDto MapToPendingListDto(Evaluation evaluation, EvaluationStep? actionableStep) =>
        new()
        {
            Id = evaluation.Id,
            EvaluateeId = evaluation.EvaluateeId,
            EvaluateeName = evaluation.Evaluatee.FullName,
            EvaluateeCode = evaluation.Evaluatee.EmployeeCode,
            EvaluateeDepartment = evaluation.Evaluatee.Department?.Name,
            EvaluateeTitle = evaluation.Evaluatee.Title,
            TemplateName = evaluation.Template.Name,
            TemplateTargetRole = evaluation.Template.TargetRole,
            PeriodName = evaluation.Period.Name,
            Status = evaluation.Status,
            NextAssigneeRole = actionableStep?.WorkflowStep?.AssignedRole ?? string.Empty,
            PendingStepName = actionableStep?.StepName,
            TotalScore = evaluation.TotalScore,
            CreatedAt = evaluation.CreatedAt
        };

    private static Dictionary<int, Dictionary<string, CriteriaScore>> BuildCriteriaScoreIndex(Evaluation evaluation)
    {
        var index = new Dictionary<int, Dictionary<string, CriteriaScore>>();

        foreach (var step in evaluation.Steps)
        {
            var role = step.WorkflowStep?.AssignedRole ?? string.Empty;
            if (string.IsNullOrEmpty(role))
                continue;

            foreach (var score in step.CriteriaScores)
            {
                if (!index.TryGetValue(score.CriteriaId, out var byRole))
                {
                    byRole = new Dictionary<string, CriteriaScore>(StringComparer.OrdinalIgnoreCase);
                    index[score.CriteriaId] = byRole;
                }

                byRole[role] = score;
            }
        }

        return index;
    }

    private static decimal? GetScoreByRole(Dictionary<string, CriteriaScore> byRole, string role) =>
        byRole.TryGetValue(role, out var score) ? score.Score : null;

    private static CriteriaScore? GetScoreEntryByRole(Dictionary<string, CriteriaScore> byRole, string role) =>
        byRole.TryGetValue(role, out var score) ? score : null;

    private static IQueryable<EvaluationListDto> ProjectToEvaluationListDto(IQueryable<Evaluation> query) =>
        query.Select(e => new EvaluationListDto
        {
            Id = e.Id,
            EvaluateeId = e.EvaluateeId,
            EvaluateeName = e.Evaluatee.FullName,
            EvaluateeCode = e.Evaluatee.EmployeeCode,
            EvaluateeDepartment = e.Evaluatee.Department != null ? e.Evaluatee.Department.Name : null,
            EvaluateeTitle = e.Evaluatee.Title,
            TemplateName = e.Template.Name,
            TemplateTargetRole = e.Template.TargetRole,
            PeriodName = e.Period.Name,
            Status = e.Status,
            NextAssigneeRole = e.Steps
                .OrderBy(s => s.WorkflowStep != null ? s.WorkflowStep.StepOrder : s.StepOrder)
                .Where(s => s.Status == EvaluationStatusConstants.Pending
                            || s.Status == EvaluationStatusConstants.InProgress)
                .Select(s => s.WorkflowStep.AssignedRole)
                .FirstOrDefault() ?? string.Empty,
            PendingStepName = e.Steps
                .OrderBy(s => s.WorkflowStep != null ? s.WorkflowStep.StepOrder : s.StepOrder)
                .Where(s => s.Status == EvaluationStatusConstants.Pending
                            || s.Status == EvaluationStatusConstants.InProgress)
                .Select(s => s.StepName)
                .FirstOrDefault(),
            TotalScore = e.TotalScore,
            CreatedAt = e.CreatedAt
        });

    private static void HideScoresForEmployeeOnly(List<EvaluationListDto> evaluations, List<string> userRoles)
    {
        if (!IsEmployeeOnly(userRoles)) return;
        foreach (var eval in evaluations)
        {
            if (eval.Status != EvaluationStatusConstants.Completed)
                eval.TotalScore = null;
        }
    }
}
