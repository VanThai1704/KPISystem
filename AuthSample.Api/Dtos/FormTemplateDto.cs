namespace AuthSample.Api.Dtos;

public sealed class FormTemplateDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TargetRole { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    /// <summary>Bắt buộc có QLTT (MiddleManager trên ReportingLine) trước khi tạo phiếu.</summary>
    public bool RequiresDirectMgr { get; set; }
    public bool RequiresHr { get; set; }
    /// <summary>Bắt buộc có QLCC trước khi tạo phiếu.</summary>
    public bool RequiresSeniorMgr { get; set; }
    public List<FormSectionDto> Sections { get; set; } = new();
}

public sealed class FormSectionDto
{
    public int Id { get; set; }
    public string SectionName { get; set; } = string.Empty;
    public string SectionType { get; set; } = string.Empty;
    public string EvaluatedBy { get; set; } = string.Empty;
    public decimal? Weight { get; set; }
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
