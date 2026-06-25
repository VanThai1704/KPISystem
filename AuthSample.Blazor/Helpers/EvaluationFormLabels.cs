using AuthSample.Blazor.Auth;
using AuthSample.Blazor.Models;

namespace AuthSample.Blazor.Helpers;

/// <summary>Nhãn phiếu: menu/nút tạo dùng chung; tên mẫu phân biệt NV vs QL cấp trung.</summary>
public static class EvaluationFormLabels
{
    public const string FormNameNhanVien = "Phiếu đánh giá KPI Nhân viên";
    public const string FormNameQlCapTrung = "Phiếu đánh giá KPI QL cấp trung";
    public const string FormNameQlCapCao = "Phiếu đánh giá KPI QL cấp cao";
    public const string CreateName = "Tạo phiếu đánh giá KPI";
    public const string CreateSubtitle =
        "Chọn kỳ và mẫu phiếu. Hệ thống chỉ hiển thị mẫu bạn được phép tạo.";

    public static bool IsQlCapTrungForm(string? templateTargetRole) =>
        string.Equals(templateTargetRole, RoleConstants.MiddleManager, StringComparison.OrdinalIgnoreCase);

    public static bool IsQlCapTrungForm(EvaluationDto evaluation) =>
        IsQlCapTrungForm(evaluation.TemplateTargetRole);

    public static bool IsQlCapTrungForm(EvaluationListDto item) =>
        IsQlCapTrungForm(item.TemplateTargetRole);

    public static bool IsQlCapCaoForm(string? templateTargetRole) =>
        string.Equals(templateTargetRole, RoleConstants.SeniorManager, StringComparison.OrdinalIgnoreCase);

    public static bool IsQlCapCaoForm(EvaluationDto evaluation) =>
        IsQlCapCaoForm(evaluation.TemplateTargetRole);

    public static bool IsQlCapCaoForm(EvaluationListDto item) =>
        IsQlCapCaoForm(item.TemplateTargetRole);

    public static string FormDisplayName(string? templateTargetRole)
    {
        if (IsQlCapCaoForm(templateTargetRole))
            return FormNameQlCapCao;
        if (IsQlCapTrungForm(templateTargetRole))
            return FormNameQlCapTrung;
        return FormNameNhanVien;
    }

    public static string FormDisplayName(bool isQlCapTrung) =>
        isQlCapTrung ? FormNameQlCapTrung : FormNameNhanVien;

    public static string DetailPageTitle(EvaluationDto evaluation) =>
        string.IsNullOrWhiteSpace(evaluation.TemplateName)
            ? FormDisplayName(evaluation.TemplateTargetRole)
            : evaluation.TemplateName;

    public static string EvaluateeCodeLabel(string? templateTargetRole)
    {
        if (IsQlCapCaoForm(templateTargetRole))
            return "Mã QL cấp cao";
        if (IsQlCapTrungForm(templateTargetRole))
            return "Mã QL cấp trung";
        return "Mã nhân viên";
    }

    public static string EvaluateeCodeLabel(bool isQlCapTrung) =>
        isQlCapTrung ? "Mã QL cấp trung" : "Mã nhân viên";

    public static string CriteriaSectionTitle(string? templateTargetRole) =>
        "Đánh giá tỷ lệ hoàn thành";

    public static string CriteriaSectionTitle(bool isQlCapTrung) =>
        "Đánh giá tỷ lệ hoàn thành";

    public static (string SelfColumn, string ManagerColumn, bool ShowSelfColumn) CriteriaColumns(string? templateTargetRole)
    {
        if (IsQlCapCaoForm(templateTargetRole))
            return ("NS tự đánh giá", "QLCC đánh giá", true);
        if (IsQlCapTrungForm(templateTargetRole))
            return ("NS tự đánh giá", "QLTT đánh giá", true);
        return ("NV tự đánh giá", "QLTT / HR", true);
    }

    public static (string SelfColumn, string ManagerColumn, bool ShowSelfColumn) CriteriaColumns(bool isQlCapTrung) =>
        isQlCapTrung
            ? ("NS tự đánh giá", "QLTT đánh giá", true)
            : ("NV tự đánh giá", "QLTT / HR", true);
}
