using AuthSample.Api.Models;

namespace AuthSample.Api.Services;

/// <summary>Quyền theo vai trò trường (AssignedRole) và bước workflow — dùng chung cho mẫu NV và QL cấp trung.</summary>
internal static class EvaluationFormAccess
{
    /// <summary>NS được đánh giá đang ở nháp hoặc bước Employee.</summary>
    public static bool IsEvaluateeSelfDeclarePhase(Evaluation evaluation, int userId)
    {
        if (evaluation.EvaluateeId != userId)
            return false;

        if (string.Equals(evaluation.Status, EvaluationStatusConstants.Draft, StringComparison.OrdinalIgnoreCase))
            return true;

        var actionable = EvaluationWorkflowHelper.GetCurrentActionableStep(evaluation.Steps);
        return actionable?.WorkflowStep != null
               && string.Equals(
                   actionable.WorkflowStep.AssignedRole,
                   RoleConstants.Employee,
                   StringComparison.OrdinalIgnoreCase);
    }

    public static void EnsureEvaluateeSelfDeclareEditableRoles(
        HashSet<string> editableRoles,
        Evaluation evaluation,
        int userId)
    {
        if (IsEvaluateeSelfDeclarePhase(evaluation, userId))
            editableRoles.Add(RoleConstants.Employee);
    }
}
