using AuthSample.Blazor.Auth;
using AuthSample.Blazor.Models;
using MudBlazor;

namespace AuthSample.Blazor.Helpers;

public static class EvaluationDisplayHelper
{
    public static string StepLabel(string? role) => role switch
    {
        RoleConstants.Employee => "Nhân viên",
        RoleConstants.MiddleManager => "QLTT",
        RoleConstants.SeniorManager => "QLCC",
        RoleConstants.HR => "HR",
        _ => string.IsNullOrEmpty(role) ? "—" : role
    };

    public static string GetStatusVietnamese(EvaluationListDto dto)
    {
        if (dto.Status == EvaluationStatusConstants.Draft)
            return "Nháp";
        if (dto.Status == EvaluationStatusConstants.Completed)
            return "Hoàn thành";

        if (dto.Status == EvaluationStatusConstants.InProgress)
        {
            var roleName = StepLabel(dto.NextAssigneeRole);
            if (roleName != "—")
                return $"Đang thực hiện (Chờ {roleName})";
            return "Đang thực hiện";
        }

        return dto.Status;
    }

    public static Color GetStatusColor(string status) => status switch
    {
        EvaluationStatusConstants.Draft => Color.Default,
        EvaluationStatusConstants.InProgress => Color.Info,
        EvaluationStatusConstants.Completed => Color.Success,
        _ => Color.Default
    };

    public static string GetStatusVietnamese(EvaluationDto eval)
    {
        if (EvaluationWorkflowStepResolver.StatusEquals(eval.Status, EvaluationStatusConstants.Draft))
            return "Nháp";
        if (EvaluationWorkflowStepResolver.StatusEquals(eval.Status, EvaluationStatusConstants.Completed))
            return "Hoàn thành";

        if (EvaluationWorkflowStepResolver.StatusEquals(eval.Status, EvaluationStatusConstants.InProgress))
        {
            if (EvaluationWorkflowStepResolver.IsParallelHrQlttWindow(eval))
                return "Đang chờ QLTT chấm điểm & HR đánh giá (song song)";

            if (EvaluationWorkflowStepResolver.IsParallelHrSmWindow(eval))
                return "Đang chờ HR đánh giá & QLCC phê duyệt (song song)";

            var activeStep = EvaluationWorkflowStepResolver.GetCurrentActionableStep(eval)
                               ?? EvaluationWorkflowStepResolver.GetCurrentActiveStep(eval);
            if (activeStep != null)
                return $"Đang chờ {activeStep.StepName}";
            return "Đang thực hiện";
        }

        return eval.Status ?? "Không xác định";
    }

    public static Color GetAssignmentStatusColor(bool isAssigned) =>
        isAssigned ? Color.Success : Color.Warning;

    public static Color GetStepChipColor(string stepStatus, bool isActive)
    {
        if (EvaluationWorkflowStepResolver.IsCompletedStatus(stepStatus))
            return Color.Success;
        if (isActive && EvaluationWorkflowStepResolver.IsRejectedStatus(stepStatus))
            return Color.Warning;
        if (isActive)
            return Color.Primary;
        return Color.Default;
    }

    public static string GetStepActionLabel(string status) => status switch
    {
        EvaluationStatusConstants.Completed => "Đã duyệt",
        EvaluationStatusConstants.Rejected => "Trả về",
        EvaluationStatusConstants.Skipped => "Bỏ qua",
        EvaluationStatusConstants.InProgress => "Đang xử lý",
        EvaluationStatusConstants.Pending => "Chờ xử lý",
        _ => status
    };

    public static Color GetStepActionColor(string status) => status switch
    {
        EvaluationStatusConstants.Completed => Color.Success,
        EvaluationStatusConstants.Rejected => Color.Error,
        EvaluationStatusConstants.InProgress => Color.Info,
        EvaluationStatusConstants.Pending => Color.Warning,
        EvaluationStatusConstants.Skipped => Color.Default,
        _ => Color.Default
    };

    public static Color GetAuditActionColor(string actionType) => actionType switch
    {
        EvaluationAuditActions.StepRejected => Color.Error,
        EvaluationAuditActions.EvaluationCompleted => Color.Success,
        EvaluationAuditActions.StepSubmitted => Color.Primary,
        EvaluationAuditActions.EvaluationCreated => Color.Dark,
        _ => Color.Default
    };

    public static string GetAuditActionIcon(string actionType) => actionType switch
    {
        EvaluationAuditActions.StepRejected => Icons.Material.Filled.Undo,
        EvaluationAuditActions.EvaluationCompleted => Icons.Material.Filled.TaskAlt,
        EvaluationAuditActions.StepSubmitted => Icons.Material.Filled.CheckCircle,
        EvaluationAuditActions.EvaluationCreated => Icons.Material.Filled.NoteAdd,
        _ => Icons.Material.Filled.Circle
    };
}
