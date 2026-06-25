using AuthSample.Api.Models;

namespace AuthSample.Api.Services;

/// <summary>
/// User có được thao tác bước workflow nào trên phiếu này (pending / submit).
/// Không mô tả quyền sửa từng cột điểm trên bảng KPI.
/// </summary>
internal sealed record EvaluationActorCapabilities(
    bool CanActAsMiddleManager,
    bool CanActAsHr,
    bool CanActAsSeniorManager,
    bool IsParallelHrQlttWindow,
    bool IsParallelHrSmWindow);

/// <summary>JWT roles + dual-role flags — tính một lần cho cả request /pending.</summary>
internal readonly struct PendingActorContext
{
    public int UserId { get; }
    public IReadOnlyList<string> ActorRoles { get; }
    public bool HasHrRole { get; }
    public bool HasMmRole { get; }
    public bool HasSmRole { get; }
    public bool HasAdminRole { get; }
    public bool HasDualHrQltt { get; }
    public bool HasDualHrSm { get; }

    private PendingActorContext(
        int userId,
        IReadOnlyList<string> actorRoles,
        bool hasHrRole,
        bool hasMmRole,
        bool hasSmRole,
        bool hasAdminRole,
        bool hasDualHrQltt,
        bool hasDualHrSm)
    {
        UserId = userId;
        ActorRoles = actorRoles;
        HasHrRole = hasHrRole;
        HasMmRole = hasMmRole;
        HasSmRole = hasSmRole;
        HasAdminRole = hasAdminRole;
        HasDualHrQltt = hasDualHrQltt;
        HasDualHrSm = hasDualHrSm;
    }

    public static PendingActorContext From(int userId, IReadOnlyList<string> actorRoles) =>
        new(
            userId,
            actorRoles,
            actorRoles.Contains(RoleConstants.HR),
            actorRoles.Contains(RoleConstants.MiddleManager),
            actorRoles.Contains(RoleConstants.SeniorManager),
            actorRoles.Contains(RoleConstants.Admin),
            EvaluationWorkflowHelper.CanDualScoreHrAndQltt(actorRoles),
            EvaluationWorkflowHelper.CanDualScoreHrAndSeniorManager(actorRoles));
}
