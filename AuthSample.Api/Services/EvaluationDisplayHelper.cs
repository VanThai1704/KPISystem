using AuthSample.Api.Models;

namespace AuthSample.Api.Services;

internal static class EvaluationDisplayHelper
{
    public static string RoleLabel(string? role) => role switch
    {
        RoleConstants.Employee => "Nhân viên",
        RoleConstants.MiddleManager => "QLTT",
        RoleConstants.SeniorManager => "QLCC",
        RoleConstants.HR => "HR",
        RoleConstants.Admin => "Admin",
        _ => string.IsNullOrWhiteSpace(role) ? "—" : role
    };

    public static (string Name, string? Code) ResolveAssigneeDisplay(
        EvaluationStep step,
        IReadOnlyDictionary<string, User> approvers)
    {
        if (step.Assignee != null)
            return (step.Assignee.FullName, step.Assignee.EmployeeCode);

        if (step.AssigneeId is > 0 && approvers.Values.FirstOrDefault(u => u.Id == step.AssigneeId) is { } matched)
            return (matched.FullName, matched.EmployeeCode);

        var role = step.WorkflowStep?.AssignedRole ?? string.Empty;
        if (!string.IsNullOrEmpty(role) && approvers.TryGetValue(role, out var user))
            return (user.FullName, user.EmployeeCode);

        return ($"{RoleLabel(role)} (chưa xác định)", null);
    }

    public static string StepActionLabel(string status) => status switch
    {
        EvaluationStatusConstants.Completed => "Đã duyệt",
        EvaluationStatusConstants.Rejected => "Trả về",
        EvaluationStatusConstants.Skipped => "Bỏ qua",
        EvaluationStatusConstants.InProgress => "Đang xử lý",
        EvaluationStatusConstants.Pending => "Chờ xử lý",
        _ => status
    };

    public static string EvaluationStatusLabel(string status) => status switch
    {
        EvaluationStatusConstants.Draft => "Nháp",
        EvaluationStatusConstants.InProgress => "Đang thực hiện",
        EvaluationStatusConstants.Completed => "Hoàn thành",
        EvaluationStatusConstants.Rejected => "Trả về",
        _ => status
    };

    public static string ResolveAuditActionLabel(string action, string role, EvaluationAuditPayload? payload) =>
        action switch
        {
            EvaluationAuditActions.EvaluationCreated => "Tạo phiếu đánh giá",
            EvaluationAuditActions.StepRejected => payload?.TargetStepName != null
                ? $"Trả phiếu về bước «{payload.TargetStepName}»"
                : "Trả phiếu",
            EvaluationAuditActions.StepSubmitted => role switch
            {
                RoleConstants.Employee => "Nộp phiếu tự đánh giá",
                RoleConstants.MiddleManager => "Duyệt điểm (QLTT)",
                RoleConstants.HR => "Duyệt điểm (HR)",
                RoleConstants.SeniorManager => "Phê duyệt bước QLCC",
                _ => "Xác nhận / Duyệt"
            },
            EvaluationAuditActions.EvaluationCompleted => "Phê duyệt & hoàn tất phiếu",
            _ => action
        };
}
