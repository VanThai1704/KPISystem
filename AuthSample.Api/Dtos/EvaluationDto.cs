namespace AuthSample.Api.Dtos;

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

    /// <summary>User được thao tác bước QLTT trên phiếu này (JWT + phân công).</summary>
    public bool CanScoreAsMiddleManager { get; set; }

    /// <summary>User được thao tác bước HR trên phiếu này (JWT + phân công).</summary>
    public bool CanScoreAsHr { get; set; }

    /// <summary>Đang trong cửa sổ chấm song song QLTT + HR (user có cả hai vai trên phiếu).</summary>
    public bool AllowDualHrQlttScoring { get; set; }

    /// <summary>User được thao tác bước QLCC trên phiếu này (JWT + phân công).</summary>
    public bool CanScoreAsSeniorManager { get; set; }

    /// <summary>Đang trong cửa sổ chấm song song HR + QLCC (sau khi QLTT xong).</summary>
    public bool AllowDualHrSmScoring { get; set; }

    /// <summary>Phiếu QL cấp trung: user vừa QLTT vừa QLCC — chấm + duyệt song song.</summary>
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
    // Column 1: Employee self-score
    public decimal? SelfScore { get; set; }
    // Column 2: Direct manager score
    public decimal? ManagerScore { get; set; }
    // HR score (for compliance section)
    public decimal? HrScore { get; set; }
    // QLCC score (final approval step)
    public decimal? SeniorManagerScore { get; set; }
    public string? Comment { get; set; }
    public string? SeniorManagerComment { get; set; }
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
