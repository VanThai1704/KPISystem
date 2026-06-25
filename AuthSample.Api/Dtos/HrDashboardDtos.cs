namespace AuthSample.Api.Dtos;

public sealed class HrDashboardDto
{
    public HrDashboardSummaryDto Summary { get; set; } = new();
    public List<HrDashboardDepartmentDto> ByDepartment { get; set; } = [];
    public List<HrDashboardTopPerformerDto> TopPerformers { get; set; } = [];
    public List<HrDashboardStatusDto> StatusBreakdown { get; set; } = [];
    public List<HrDashboardTemplateDto> ByTemplate { get; set; } = [];
}

public sealed class HrDashboardTemplateDto
{
    public int TemplateId { get; set; }
    public string TemplateName { get; set; } = "";
    public string TargetRole { get; set; } = "";
    public int EvaluationCount { get; set; }
    public int CompletedCount { get; set; }
    public int InProgressCount { get; set; }
    public decimal? AverageScore { get; set; }
}

public sealed class HrDashboardSummaryDto
{
    public int TotalEvaluations { get; set; }
    public int CompletedCount { get; set; }
    public int InProgressCount { get; set; }
    public decimal? AverageScore { get; set; }
}

public sealed class HrDashboardDepartmentDto
{
    public int? DepartmentId { get; set; }
    public string DepartmentName { get; set; } = "";
    public int EvaluationCount { get; set; }
    public int CompletedCount { get; set; }
    public decimal? AverageScore { get; set; }
}

public sealed class HrDashboardTopPerformerDto
{
    public int EvaluationId { get; set; }
    public int EvaluateeId { get; set; }
    public string EvaluateeName { get; set; } = "";
    public string? EvaluateeCode { get; set; }
    public string? DepartmentName { get; set; }
    public string TemplateName { get; set; } = "";
    public string PeriodName { get; set; } = "";
    public decimal TotalScore { get; set; }
}

public sealed class HrDashboardStatusDto
{
    public string Status { get; set; } = "";
    public int Count { get; set; }
}

public sealed class HrDashboardExportRowDto
{
    public string? EvaluateeCode { get; set; }
    public string EvaluateeName { get; set; } = "";
    public string? DepartmentName { get; set; }
    public string TemplateName { get; set; } = "";
    public string PeriodName { get; set; } = "";
    public string Status { get; set; } = "";
    public decimal? TotalScore { get; set; }
}
