namespace AuthSample.Blazor.Models;

public sealed class KpiEvaluationCriteriaRow
{
    public bool IsSectionHeader { get; set; }
    public string SectionName { get; set; } = string.Empty;
    public decimal SectionWeight { get; set; }

    public int CriteriaId { get; set; }
    public string CriterionName { get; set; } = string.Empty;
    public decimal Weight { get; set; }
    public decimal MaxScore { get; set; }
    public string EvaluatedBy { get; set; } = string.Empty;

    public decimal? SelfScore { get; set; }
    public decimal? ManagerOrHrScore { get; set; }
}
