namespace AuthSample.Blazor.Models;

public sealed class EvaluationPeriodDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string PeriodType { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsActive { get; set; }
}

public sealed class FormTemplateDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TargetRole { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool RequiresDirectMgr { get; set; }
    public bool RequiresHr { get; set; }
    public bool RequiresSeniorMgr { get; set; }
    public List<FormSectionDto> Sections { get; set; } = new();
}

public sealed class FormSectionDto
{
    public int Id { get; set; }
    public string SectionName { get; set; } = string.Empty;
    public string SectionType { get; set; } = string.Empty;
    public string EvaluatedBy { get; set; } = string.Empty;
    public decimal Weight { get; set; }
    public List<CriterionDto> Criteria { get; set; } = new();
}

public sealed class CriterionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal MaxScore { get; set; }
    public decimal Weight { get; set; }
    public int DisplayOrder { get; set; }
}

public sealed class CreateEvaluationDto
{
    public int TemplateId { get; set; }
    public int PeriodId { get; set; }
}

public sealed class EvaluationDto
{
    public int Id { get; set; }
    public int EvaluateeId { get; set; }
    public string EvaluateeName { get; set; } = string.Empty;
    public string? EvaluateeCode { get; set; }
    public string? EvaluateeDepartment { get; set; }
    public string? EvaluateeTitle { get; set; }
    public int TemplateId { get; set; }
    public string TemplateName { get; set; } = string.Empty;
    public string TemplateTargetRole { get; set; } = string.Empty;
    public int PeriodId { get; set; }
    public string PeriodName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal? TotalScore { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<EvaluationSectionDto> Sections { get; set; } = new();
    public List<EvaluationStepDto> Steps { get; set; } = new();
    public bool CanScoreAsMiddleManager { get; set; }
    public bool CanScoreAsHr { get; set; }
    public bool CanScoreAsSeniorManager { get; set; }
    public bool AllowDualHrQlttScoring { get; set; }
    public bool AllowDualHrSmScoring { get; set; }
    public bool AllowDualQlttQlccScoring { get; set; }
}

public sealed class EvaluationStepDto
{
    public int Id { get; set; }
    public string StepName { get; set; } = string.Empty;
    public string AssignedRole { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int? AssigneeId { get; set; }
    public int StepOrder { get; set; }
    public bool CanReject { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public sealed class EvaluationSectionDto
{
    public int SectionId { get; set; }
    public string SectionName { get; set; } = string.Empty;
    public string SectionType { get; set; } = string.Empty;
    public decimal SectionWeight { get; set; }
    public string EvaluatedBy { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public List<CriterionScoreDto> CriteriaScores { get; set; } = new();
    public List<FormFieldValueDto> FormFields { get; set; } = new();
}

public sealed class CriterionScoreDto
{
    public int CriterionId { get; set; }
    public string CriterionName { get; set; } = string.Empty;
    public decimal MaxScore { get; set; }
    public decimal Weight { get; set; }
    public decimal? SelfScore { get; set; }
    public decimal? ManagerScore { get; set; }
    public decimal? HrScore { get; set; }
    public decimal? SeniorManagerScore { get; set; }
    public string? Comment { get; set; }
    public string? SeniorManagerComment { get; set; }
}

public sealed class SubmitScoreDto
{
    public int EvaluationId { get; set; }
    public int CriteriaId { get; set; }
    public decimal Score { get; set; }
    public string? Comment { get; set; }
}

public sealed class FormFieldValueDto
{
    public int FormFieldId { get; set; }
    public int? ParentFieldId { get; set; }
    public string Label { get; set; } = string.Empty;
    public string FieldType { get; set; } = "textarea";
    public string AssignedRole { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public bool IsRequired { get; set; }
    public string? Value { get; set; }
}

public sealed class SubmitFreeTextDto
{
    public int EvaluationId { get; set; }
    public int FormFieldId { get; set; }
    public string? Value { get; set; }
}

public sealed class EvaluationListDto
{
    public int Id { get; set; }
    public int EvaluateeId { get; set; }
    public string EvaluateeName { get; set; } = string.Empty;
    public string? EvaluateeCode { get; set; }
    public string? EvaluateeDepartment { get; set; }
    public string? EvaluateeTitle { get; set; }
    public string TemplateName { get; set; } = string.Empty;
    public string TemplateTargetRole { get; set; } = string.Empty;
    public string PeriodName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string NextAssigneeRole { get; set; } = string.Empty;
    public string? PendingStepName { get; set; }
    public decimal? TotalScore { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class PagedResultDto<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;
}
