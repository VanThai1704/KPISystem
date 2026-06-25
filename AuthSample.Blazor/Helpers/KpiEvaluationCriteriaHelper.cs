using AuthSample.Blazor.Auth;
using AuthSample.Blazor.Models;

namespace AuthSample.Blazor.Helpers;

public static class KpiEvaluationCriteriaHelper
{
    public static List<KpiEvaluationCriteriaRow> LoadRows(EvaluationDto evaluation)
    {
        var rows = new List<KpiEvaluationCriteriaRow>();

        foreach (var section in evaluation.Sections)
        {
            if (!string.Equals(section.SectionType, "criteria", StringComparison.OrdinalIgnoreCase))
                continue;

            rows.Add(new KpiEvaluationCriteriaRow
            {
                IsSectionHeader = true,
                SectionName = section.SectionName,
                SectionWeight = section.SectionWeight
            });

            foreach (var c in section.CriteriaScores)
            {
                rows.Add(new KpiEvaluationCriteriaRow
                {
                    IsSectionHeader = false,
                    CriteriaId = c.CriterionId,
                    CriterionName = c.CriterionName,
                    Weight = c.Weight,
                    MaxScore = c.MaxScore,
                    EvaluatedBy = section.EvaluatedBy,
                    SelfScore = c.SelfScore,
                    ManagerOrHrScore = string.Equals(section.EvaluatedBy, RoleConstants.HR, StringComparison.OrdinalIgnoreCase)
                        ? c.HrScore
                        : c.ManagerScore
                });
            }
        }

        return rows;
    }

    public static IEnumerable<EvaluationSectionDto> GetFreeTextSections(EvaluationDto evaluation) =>
        evaluation.Sections
            .Where(s => string.Equals(s.SectionType, "freetext", StringComparison.OrdinalIgnoreCase) && s.FormFields.Any())
            .OrderBy(s => s.DisplayOrder);
}
