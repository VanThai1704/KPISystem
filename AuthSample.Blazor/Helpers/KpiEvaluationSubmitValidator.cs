using AuthSample.Blazor.Models;

namespace AuthSample.Blazor.Helpers;

public sealed record KpiSubmitValidationResult(bool IsValid, string? ErrorMessage);

/// <summary>Kiểm tra trước khi nộp/duyệt phiếu — gom một chỗ thay vì rải trong KpiEvaluation.razor.</summary>
public static class KpiEvaluationSubmitValidator
{
    public static KpiSubmitValidationResult ValidateContent(
        EvaluationDto evaluation,
        IReadOnlyList<string> validationRoles,
        IEnumerable<KpiEvaluationCriteriaRow> criteriaRows,
        bool skipScoreCheck)
    {
        var missingFreeText = KpiEvaluationWorkflowHelper.GetMissingRequiredFreeTextFieldsForRoles(
            evaluation, validationRoles);
        if (missingFreeText.Count > 0)
        {
            return Fail(
                $"Chưa điền đủ nội dung bắt buộc ({missingFreeText.Count} mục): {string.Join(", ", missingFreeText.Take(3))}{(missingFreeText.Count > 3 ? "..." : "")}");
        }

        var purposeError = KpiEvaluationWorkflowHelper.GetPurposeSelectionErrorForRoles(evaluation, validationRoles);
        if (purposeError != null)
            return Fail(purposeError);

        foreach (var role in validationRoles)
        {
            var salaryError = KpiSalaryAdjustmentValidation.GetSalaryAdjustmentError(evaluation, role);
            if (salaryError != null)
                return Fail(salaryError);
        }

        if (skipScoreCheck)
            return Ok();

        var missingScores = KpiEvaluationWorkflowHelper.GetMissingScoresForRoles(evaluation, validationRoles, criteriaRows);
        if (missingScores.Count > 0)
        {
            return Fail(
                $"Chưa chấm đủ điểm. Còn thiếu {missingScores.Count} tiêu chí: {string.Join(", ", missingScores.Take(3))}{(missingScores.Count > 3 ? "..." : "")}");
        }

        return Ok();
    }

    public static bool HasEditableScores(
        IEnumerable<KpiEvaluationCriteriaRow> criteriaRows,
        KpiEvaluationStepContext step) =>
        criteriaRows.Any(c => !c.IsSectionHeader
                              && (step.CanEditSelfScore() || step.CanEditColumn2(c.EvaluatedBy)));

    private static KpiSubmitValidationResult Ok() => new(true, null);

    private static KpiSubmitValidationResult Fail(string message) => new(false, message);
}
