using System.Security.Claims;

namespace AuthSample.Blazor.Auth;

public sealed class KpiUserRoles
{
    public bool IsEmployee { get; init; }
    public bool IsHR { get; init; }
    public bool IsMiddleManager { get; init; }
    public bool IsSeniorManager { get; init; }
    public bool IsAdmin { get; init; }
    public bool IsSeniorManagerOrAdmin => IsAdmin || IsSeniorManager;
    public bool CanCreateEvaluation => IsEmployee || IsMiddleManager || IsSeniorManager;
    /// <summary>Admin thuần — chỉ xem phiếu, không chấm / sửa / duyệt / trả phiếu.</summary>
    public bool IsAdminOnly =>
        IsAdmin && !IsEmployee && !IsHR && !IsMiddleManager && !IsSeniorManager;
    public int UserId { get; init; }

    public static KpiUserRoles From(ClaimsPrincipal user)
    {
        var userIdStr = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? user.FindFirst("sub")?.Value
            ?? "0";
        int.TryParse(userIdStr, out var userId);

        return new KpiUserRoles
        {
            IsEmployee = HasRole(user, RoleConstants.Employee),
            IsHR = HasRole(user, RoleConstants.HR),
            IsMiddleManager = HasRole(user, RoleConstants.MiddleManager),
            IsSeniorManager = HasRole(user, RoleConstants.SeniorManager),
            IsAdmin = HasRole(user, RoleConstants.Admin),
            UserId = userId
        };
    }

    public static bool HasRole(ClaimsPrincipal user, string role) =>
        user.IsInRole(role)
        || user.Claims.Any(c =>
            (c.Type == ClaimTypes.Role || c.Type.Equals("role", StringComparison.OrdinalIgnoreCase))
            && string.Equals(c.Value, role, StringComparison.OrdinalIgnoreCase));
}
