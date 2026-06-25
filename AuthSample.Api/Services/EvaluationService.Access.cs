using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Services;

/// <summary>Kiểm tra quyền truy cập phiếu đánh giá.</summary>
public sealed partial class EvaluationService
{
    private const string AdminEvaluationWriteDeniedMessage =
        "Quản trị viên chỉ được xem phiếu, không được chấm điểm hoặc chỉnh sửa (kể cả khi phiếu đã được gán lại / trả về).";

    private static List<string> WorkflowActorRoles(List<string> userRoles) =>
        userRoles.Where(r => !string.Equals(r, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase)).ToList();

    private static bool IsAdminOnlyEvaluator(List<string> userRoles) =>
        userRoles.Contains(RoleConstants.Admin) && WorkflowActorRoles(userRoles).Count == 0;

    private static (bool Denied, string? Message) DenyIfAdminOnlyWrite(List<string> userRoles)
    {
        if (!IsAdminOnlyEvaluator(userRoles))
            return (false, null);

        return (true, AdminEvaluationWriteDeniedMessage);
    }

    private static string GetPrimaryRole(List<string> roles)
    {
        if (roles.Contains(RoleConstants.Admin)) return RoleConstants.Admin;
        if (roles.Contains(RoleConstants.HR)) return RoleConstants.HR;
        if (roles.Contains(RoleConstants.SeniorManager)) return RoleConstants.SeniorManager;
        if (roles.Contains(RoleConstants.MiddleManager)) return RoleConstants.MiddleManager;
        return RoleConstants.Employee;
    }

    private static bool IsEmployeeOnly(List<string> userRoles)
    {
        return userRoles.Contains(RoleConstants.Employee) &&
               !userRoles.Contains(RoleConstants.Admin) &&
               !userRoles.Contains(RoleConstants.SeniorManager) &&
               !userRoles.Contains(RoleConstants.MiddleManager) &&
               !userRoles.Contains(RoleConstants.HR);
    }

    private static bool IsManager(List<string> roles)
    {
        return roles.Contains(RoleConstants.MiddleManager)
            || roles.Contains(RoleConstants.SeniorManager);
    }

    private static bool CanAccessEvaluationWithAssignments(
        int userId,
        List<string> roles,
        Evaluation evaluation,
        ReportingLine? reportingLine,
        HrAssignment? hrAssignment)
    {
        if (roles.Contains(RoleConstants.Admin))
            return true;

        if (evaluation.EvaluateeId == userId)
            return true;

        if (roles.Contains(RoleConstants.MiddleManager) && reportingLine?.MiddleManagerId == userId)
            return true;

        if (roles.Contains(RoleConstants.SeniorManager) && reportingLine?.SeniorManagerId == userId)
            return true;

        if (roles.Contains(RoleConstants.HR) && hrAssignment?.HrUserId == userId)
            return true;

        return false;
    }

    private async Task<bool> CanAccessEvaluationAsync(int userId, List<string> roles, Evaluation evaluation, CancellationToken cancellationToken = default)
    {
        // Admins can always VIEW (to manage/delete)
        if (roles.Contains(RoleConstants.Admin)) return true;

        return await IsUserRelatedToEvaluation(userId, roles, evaluation, cancellationToken);
    }

    private async Task<bool> IsUserRelatedToEvaluation(int userId, List<string> roles, Evaluation evaluation, CancellationToken cancellationToken = default)
    {
        if (evaluation.EvaluateeId == userId)
            return true;

        var today = DateOnly.FromDateTime(DateTime.Today);

        if (roles.Contains(RoleConstants.MiddleManager) || roles.Contains(RoleConstants.SeniorManager))
        {
            bool isMiddleManager = roles.Contains(RoleConstants.MiddleManager);
            bool isSeniorManager = roles.Contains(RoleConstants.SeniorManager);

            var isManager = await _db.ReportingLines
                .AnyAsync(r => r.EmployeeId == evaluation.EvaluateeId
                               && r.EffectiveFrom <= today
                               && (r.EffectiveTo == null || r.EffectiveTo >= today)
                               && ((isMiddleManager && r.MiddleManagerId == userId) || (isSeniorManager && r.SeniorManagerId == userId)),
                    cancellationToken);
            if (isManager) return true;
        }

        if (roles.Contains(RoleConstants.HR))
        {
            var isHrAssigned = await _db.HrAssignments
                .AnyAsync(ha => ha.EmployeeId == evaluation.EvaluateeId
                              && ha.HrUserId == userId
                              && (ha.EffectiveTo == null || ha.EffectiveTo >= today), cancellationToken);
            if (isHrAssigned) return true;
        }

        return false;
    }

    private async Task<bool> CanSubmitScoresAsync(int userId, List<string> roles, Evaluation evaluation, CancellationToken cancellationToken = default)
    {
        if (IsAdminOnlyEvaluator(roles))
            return false;

        if (evaluation.Status != EvaluationStatusConstants.InProgress && evaluation.Status != EvaluationStatusConstants.Draft)
            return false;

        return await IsUserRelatedToEvaluation(userId, roles, evaluation, cancellationToken);
    }
}
