using AuthSample.Blazor.Auth;
using AuthSample.Blazor.Models;
using MudBlazor;

namespace AuthSample.Blazor.Helpers;

public static class KpiEvaluationWorkflowHelper
{
    public sealed class ConfirmDialogContent
    {
        public string Title { get; init; } = "Xác nhận";
        public string Message { get; init; } = "";
        public string? Detail { get; init; }
        public string ConfirmText { get; init; } = "Xác nhận";
        public Color ConfirmColor { get; init; } = Color.Primary;
        public string Icon { get; init; } = Icons.Material.Filled.HelpOutline;
    }

    public static ConfirmDialogContent BuildConfirmDialog(KpiEvaluationStepContext step, KpiUserRoles roles) =>
        BuildConfirmDialog(
            roles,
            step.ActiveStepRole,
            step.IsDualHrQlttScoreWindow,
            step.IsDualHrSmScoreWindow,
            step.IsMiddleManagerPipeline);

    public static ConfirmDialogContent BuildConfirmDialog(
        KpiUserRoles roles,
        string activeStepRole,
        bool dualHrQltt = false,
        bool dualHrSm = false,
        bool middleManagerPipeline = false)
    {
        var isSmOnly = string.Equals(activeStepRole, RoleConstants.SeniorManager, StringComparison.OrdinalIgnoreCase)
                       && !dualHrSm;
        var usesSmApproveUi = isSmOnly || dualHrSm;
        var isQlttStep = string.Equals(activeStepRole, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase);
        return new ConfirmDialogContent
        {
            Title = usesSmApproveUi
                ? "Phê duyệt phiếu"
                : (roles.IsEmployee ? "Nộp phiếu" : "Duyệt điểm"),
            Message = usesSmApproveUi
                ? dualHrSm
                    ? "Bạn có chắc muốn phê duyệt tổng điểm và hoàn tất phiếu (đồng thời chốt phần HR)?"
                    : "Bạn có chắc muốn phê duyệt và hoàn tất phiếu đánh giá này?"
                : dualHrQltt
                    ? "Bạn có chắc muốn duyệt phiếu (chấm điểm QLTT và HR cùng lúc)?"
                    : $"Bạn có chắc muốn {(roles.IsEmployee ? "nộp" : "duyệt")} phiếu đánh giá này?",
            Detail = usesSmApproveUi
                ? dualHrSm
                    ? "Điểm tổng được tính từ đánh giá QLTT/HR. Sau khi phê duyệt, phần HR và QLCC sẽ được khóa; phiếu hoàn tất."
                    : middleManagerPipeline
                        ? "QLCC phê duyệt kết quả; điểm tổng được tính từ phần QLTT đánh giá. Sau khi phê duyệt, bạn không thể sửa đổi."
                        : "QLCC chỉ xác nhận phê duyệt; điểm tổng được tính từ đánh giá QLTT/HR. Sau khi phê duyệt, bạn không thể sửa đổi."
                : dualHrQltt
                    ? "Sau khi duyệt, cả phần QLTT và HR sẽ được khóa; phiếu chuyển sang bước QLCC."
                    : middleManagerPipeline && isQlttStep
                        ? "Sau khi duyệt, phiếu chuyển QLCC phê duyệt kết quả; bạn không thể chỉnh sửa phần QLTT."
                        : $"Sau khi {(roles.IsEmployee ? "nộp" : "duyệt")}, bạn sẽ không thể chỉnh sửa phần của mình.",
            ConfirmText = usesSmApproveUi ? "Phê duyệt" : (roles.IsEmployee ? "Nộp phiếu" : "Duyệt"),
            ConfirmColor = usesSmApproveUi ? Color.Success : Color.Primary,
            Icon = usesSmApproveUi ? Icons.Material.Filled.Verified : Icons.Material.Filled.Send
        };
    }

    public static List<string> GetMissingScores(EvaluationDto evaluation, string activeStepRole, IEnumerable<KpiEvaluationCriteriaRow> rows)
    {
        var missing = new List<string>();
        var hasMiddleManagerStep = evaluation.Steps.Any(s =>
            string.Equals(s.AssignedRole, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase));

        foreach (var item in rows.Where(c => !c.IsSectionHeader))
        {
            if (string.Equals(activeStepRole, RoleConstants.Employee, StringComparison.OrdinalIgnoreCase))
            {
                if (!item.SelfScore.HasValue)
                    missing.Add(item.CriterionName);
            }
            else
            {
                var targetEvaluatedBy = item.EvaluatedBy;
                if (!hasMiddleManagerStep
                    && string.Equals(activeStepRole, RoleConstants.SeniorManager, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(targetEvaluatedBy, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase))
                {
                    if (!item.ManagerOrHrScore.HasValue)
                        missing.Add(item.CriterionName);
                }
                else if (string.Equals(activeStepRole, targetEvaluatedBy, StringComparison.OrdinalIgnoreCase))
                {
                    if (!item.ManagerOrHrScore.HasValue)
                        missing.Add(item.CriterionName);
                }
            }
        }

        return missing;
    }

    public static List<string> GetMissingScoresForRoles(
        EvaluationDto evaluation,
        IEnumerable<string> roles,
        IEnumerable<KpiEvaluationCriteriaRow> rows)
    {
        var missing = new List<string>();
        foreach (var role in roles)
            missing.AddRange(GetMissingScores(evaluation, role, rows));

        return missing;
    }

    public static List<string> GetMissingRequiredFreeTextFields(EvaluationDto evaluation, string activeStepRole) =>
        evaluation.Sections
            .SelectMany(section => section.FormFields
                .Where(f => string.Equals(f.AssignedRole, activeStepRole, StringComparison.OrdinalIgnoreCase)
                            && IsFieldApplicableForSubmit(section, f)
                            && f.IsRequired
                            && IsFieldValueMissing(f))
                .Select(f => f.Label))
            .ToList();

    public static List<string> GetMissingRequiredFreeTextFieldsForRoles(
        EvaluationDto evaluation,
        IEnumerable<string> roles)
    {
        var missing = new List<string>();
        foreach (var role in roles)
            missing.AddRange(GetMissingRequiredFreeTextFields(evaluation, role));

        return missing;
    }

    public static string? GetPurposeSelectionErrorForRoles(EvaluationDto evaluation, IEnumerable<string> roles)
    {
        foreach (var role in roles)
        {
            var error = GetPurposeSelectionError(evaluation, role);
            if (error != null)
                return error;
        }

        return null;
    }

    public static bool IsPurposeStyleSection(EvaluationSectionDto section) =>
        EvaluationPurposeValidation.IsPurposeStyleSection(section);

    public static string? GetPurposeSelectionError(EvaluationDto evaluation, string activeStepRole) =>
        EvaluationPurposeValidation.ValidateEvaluation(evaluation, activeStepRole);

    public static bool IsFieldApplicableForSubmit(EvaluationSectionDto section, FormFieldValueDto field)
    {
        if (string.Equals(field.FieldType, "group", StringComparison.OrdinalIgnoreCase))
            return false;

        return KpiSalaryAdjustmentValidation.IsFieldEnabled(section, field);
    }

    public static bool IsFieldValueMissing(FormFieldValueDto field) =>
        EvaluationFormFieldRules.IsFieldValueMissing(field.FieldType, field.Value);

    public static decimal? GetEditableScore(KpiEvaluationStepContext step, KpiEvaluationCriteriaRow item)
    {
        if (step.CanEditSelfScore())
            return item.SelfScore;
        if (step.CanEditColumn2(item.EvaluatedBy))
            return item.ManagerOrHrScore;
        return null;
    }

    public static List<SubmitScoreDto> CollectEditableScores(
        EvaluationDto evaluation,
        KpiEvaluationStepContext step,
        IEnumerable<KpiEvaluationCriteriaRow> rows)
    {
        var pendingScores = new List<SubmitScoreDto>();
        foreach (var item in rows.Where(c => !c.IsSectionHeader))
        {
            var score = GetEditableScore(step, item);
            if (!score.HasValue)
                continue;

            pendingScores.Add(new SubmitScoreDto
            {
                EvaluationId = evaluation.Id,
                CriteriaId = item.CriteriaId,
                Score = score.Value
            });
        }

        return pendingScores;
    }

    public static string SubmitActionLabel(KpiUserRoles roles, bool isEvaluateeSelfDeclare = false) =>
        isEvaluateeSelfDeclare || roles.IsEmployee ? "Nộp phiếu" : "Duyệt điểm";

    public static string DraftSaveSuccessLabel(bool usesSeniorManagerActionBar) =>
        usesSeniorManagerActionBar ? "Lưu nháp thành công" : "Lưu kê khai thành công";

    public static string DraftSaveFailureLabel(bool usesSeniorManagerActionBar) =>
        usesSeniorManagerActionBar ? "Lưu nháp thất bại" : "Lưu kê khai thất bại";
}
