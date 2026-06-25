using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Extensions;

/// <summary>Reusable Include chains cho Evaluation queries — giảm duplication.</summary>
internal static class EvaluationQueryExtensions
{
    /// <summary>Steps + WorkflowStep + CriteriaScores (dùng cho submit/draft/reject).</summary>
    public static IQueryable<Evaluation> IncludeStepsWithScores(this IQueryable<Evaluation> query) =>
        query
            .Include(e => e.Steps).ThenInclude(s => s.WorkflowStep)
            .Include(e => e.Steps).ThenInclude(s => s.CriteriaScores);

    /// <summary>Template + Sections + Criteria + FormFields (dùng cho submit/calculate).</summary>
    public static IQueryable<Evaluation> IncludeTemplateWithSections(this IQueryable<Evaluation> query) =>
        query
            .Include(e => e.Template).ThenInclude(t => t.Sections).ThenInclude(s => s.Criteria)
            .Include(e => e.Template).ThenInclude(t => t.Sections).ThenInclude(s => s.FormFields);

    /// <summary>Full graph cho detail view — tất cả includes cần cho MapToDto.</summary>
    public static IQueryable<Evaluation> IncludeFullGraph(this IQueryable<Evaluation> query) =>
        query
            .Include(e => e.Evaluatee).ThenInclude(u => u.Department)
            .Include(e => e.Template).ThenInclude(t => t.Sections).ThenInclude(s => s.Criteria)
            .Include(e => e.Template).ThenInclude(t => t.Sections).ThenInclude(s => s.FormFields)
            .Include(e => e.Template).ThenInclude(t => t.Workflow).ThenInclude(w => w!.Steps)
            .Include(e => e.Period)
            .Include(e => e.Steps).ThenInclude(s => s.WorkflowStep)
            .Include(e => e.Steps).ThenInclude(s => s.CriteriaScores)
            .Include(e => e.FormFieldValues)
            .AsSplitQuery();
}
