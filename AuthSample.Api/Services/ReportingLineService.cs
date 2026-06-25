using AuthSample.Api.Data;
using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Services;

public sealed class ReportingLineService : IReportingLineService
{
    private readonly ApplicationDbContext _db;

    public ReportingLineService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<ReportingLineEmployeeDto>> GetNhanVienAssignmentsAsync(
        string scope,
        int currentUserId,
        List<string> currentRoles,
        CancellationToken cancellationToken = default) =>
        GetAssignmentsCoreAsync(scope, ReportingLineEvaluateeKind.NhanVien, currentUserId, currentRoles, cancellationToken);

    public Task<List<ReportingLineEmployeeDto>> GetQlCapTrungAssignmentsAsync(
        string scope,
        int currentUserId,
        List<string> currentRoles,
        CancellationToken cancellationToken = default) =>
        GetAssignmentsCoreAsync(scope, ReportingLineEvaluateeKind.QlCapTrung, currentUserId, currentRoles, cancellationToken);

    public Task<List<ReportingLineEmployeeDto>> GetQlCapCaoAssignmentsAsync(
        string scope,
        int currentUserId,
        List<string> currentRoles,
        CancellationToken cancellationToken = default) =>
        GetAssignmentsCoreAsync(scope, ReportingLineEvaluateeKind.QlCapCao, currentUserId, currentRoles, cancellationToken);

    private async Task<List<ReportingLineEmployeeDto>> GetAssignmentsCoreAsync(
        string scope,
        ReportingLineEvaluateeKind evaluateeKind,
        int currentUserId,
        List<string> currentRoles,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var isAdmin = currentRoles.Contains(RoleConstants.Admin);
        var isHr = currentRoles.Contains(RoleConstants.HR);
        var isMiddleManager = currentRoles.Contains(RoleConstants.MiddleManager);
        var isSeniorManager = currentRoles.Contains(RoleConstants.SeniorManager);

        var evaluateeQuery = _db.Users
            .AsNoTracking()
            .Include(u => u.Department)
            .Include(u => u.Roles)
            .AsQueryable();

        evaluateeQuery = evaluateeKind switch
        {
            ReportingLineEvaluateeKind.NhanVien => evaluateeQuery.Where(u =>
                u.Roles.Any(r => r.Name == RoleConstants.Employee)
                && !u.Roles.Any(r => r.Name == RoleConstants.MiddleManager)
                && !u.Roles.Any(r => r.Name == RoleConstants.SeniorManager)),
            ReportingLineEvaluateeKind.QlCapTrung => evaluateeQuery.Where(u =>
                u.Roles.Any(r => r.Name == RoleConstants.MiddleManager)
                && !u.Roles.Any(r => r.Name == RoleConstants.SeniorManager)),
            ReportingLineEvaluateeKind.QlCapCao => evaluateeQuery.Where(u =>
                u.Roles.Any(r => r.Name == RoleConstants.SeniorManager)),
            _ => evaluateeQuery.Where(_ => false)
        };

        if (!isAdmin && !isHr)
        {
            if (!isMiddleManager && !isSeniorManager)
                return [];

            evaluateeQuery = evaluateeQuery.Where(u => _db.ReportingLines.Any(r =>
                r.EmployeeId == u.Id
                && r.EffectiveFrom <= today
                && (r.EffectiveTo == null || r.EffectiveTo >= today)
                && ((isMiddleManager && r.MiddleManagerId == currentUserId)
                    || (isSeniorManager && r.SeniorManagerId == currentUserId))));
        }
        else if (isAdmin)
        {
            evaluateeQuery = scope switch
            {
                "assigned" => evaluateeQuery.Where(u => _db.ReportingLines.Any(r =>
                    r.EmployeeId == u.Id
                    && r.MiddleManagerId != null
                    && r.EffectiveFrom <= today
                    && (r.EffectiveTo == null || r.EffectiveTo >= today))),
                "unassigned" => evaluateeQuery.Where(u => !_db.ReportingLines.Any(r =>
                    r.EmployeeId == u.Id
                    && r.MiddleManagerId != null
                    && r.EffectiveFrom <= today
                    && (r.EffectiveTo == null || r.EffectiveTo >= today))),
                _ => evaluateeQuery
            };
        }

        var results = await evaluateeQuery
            .OrderBy(u => u.FullName)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.EmployeeCode,
                DepartmentName = u.Department != null ? u.Department.Name : null,
                u.Title,
                ActiveLine = _db.ReportingLines
                    .Where(r => r.EmployeeId == u.Id
                                && r.EffectiveFrom <= today
                                && (r.EffectiveTo == null || r.EffectiveTo >= today))
                    .OrderByDescending(r => r.EffectiveFrom)
                    .ThenByDescending(r => r.Id)
                    .Select(r => new
                    {
                        MiddleManagerId = r.MiddleManagerId,
                        MiddleManagerName = r.MiddleManager != null
                            ? (!string.IsNullOrEmpty(r.MiddleManager.FullName) ? r.MiddleManager.FullName : r.MiddleManager.Username)
                            : null,
                        SeniorManagerId = r.SeniorManagerId,
                        SeniorManagerName = r.SeniorManager != null
                            ? (!string.IsNullOrEmpty(r.SeniorManager.FullName) ? r.SeniorManager.FullName : r.SeniorManager.Username)
                            : null,
                    })
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        return results.Select(r => new ReportingLineEmployeeDto
        {
            EmployeeId = r.Id,
            EmployeeName = r.FullName,
            EmployeeCode = r.EmployeeCode,
            DepartmentName = r.DepartmentName,
            Title = r.Title,
            MiddleManagerId = NormalizeManagerId(r.ActiveLine?.MiddleManagerId),
            MiddleManagerName = r.ActiveLine?.MiddleManagerName,
            SeniorManagerId = NormalizeManagerId(r.ActiveLine?.SeniorManagerId),
            SeniorManagerName = r.ActiveLine?.SeniorManagerName
        }).ToList();
    }

    public async Task<List<ManagerOptionDto>> GetManagerOptionsAsync(string managerRole, CancellationToken cancellationToken = default)
    {
        return await _db.Users
            .AsNoTracking()
            .Where(u => u.Roles.Any(r => r.Name == managerRole))
            .OrderBy(u => u.FullName)
            .Select(u => new ManagerOptionDto
            {
                Id = u.Id,
                Name = u.FullName,
                EmployeeCode = u.EmployeeCode
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<(bool Success, string Message)> AssignManagerAsync(
        AssignManagerRequest request,
        int currentUserId,
        List<string> currentRoles,
        CancellationToken cancellationToken = default)
    {
        if (!CanAssignManagers(currentRoles))
            return (false, "Không có quyền phân công.");

        var evaluatee = await _db.Users
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Id == request.EmployeeId, cancellationToken);
        if (evaluatee == null)
            return (false, "Không tìm thấy người được phân công.");

        var evaluateeRoles = evaluatee.Roles.Select(r => r.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!evaluateeRoles.Contains(RoleConstants.Employee)
            && !evaluateeRoles.Contains(RoleConstants.MiddleManager)
            && !evaluateeRoles.Contains(RoleConstants.SeniorManager))
            return (false, "Chỉ phân công cho nhân viên, QL cấp trung hoặc QL cấp cao.");

        var today = DateOnly.FromDateTime(DateTime.Today);
        var (allowed, denyMessage, _) = await ValidateAssignmentPermissionAsync(
            request.EmployeeId, currentUserId, currentRoles, today, cancellationToken);
        if (!allowed)
            return (false, denyMessage);

        if (request.MiddleManagerId == request.EmployeeId)
            return (false, "Không thể tự phân công làm QLTT của chính mình.");

        if (request.SeniorManagerId == request.EmployeeId)
            return (false, "Không thể tự phân công làm QLCC của chính mình.");

        if (request.MiddleManagerId.HasValue)
        {
            var qlttOk = await _db.Users.AnyAsync(
                u => u.Id == request.MiddleManagerId
                     && u.Roles.Any(r => r.Name == RoleConstants.MiddleManager),
                cancellationToken);
            if (!qlttOk)
                return (false, "QLTT phải là user có role Quản lý cấp trung (MiddleManager).");
        }

        if (request.SeniorManagerId.HasValue)
        {
            var qlccOk = await _db.Users.AnyAsync(
                u => u.Id == request.SeniorManagerId
                     && u.Roles.Any(r => r.Name == RoleConstants.SeniorManager),
                cancellationToken);
            if (!qlccOk)
                return (false, "QLCC phải là user có role Quản lý cấp cao (SeniorManager).");
        }

        var allLines = await _db.ReportingLines
            .Where(r => r.EmployeeId == request.EmployeeId)
            .ToListAsync(cancellationToken);

        var todayLines = allLines.Where(r => r.EffectiveFrom == today).ToList();
        _db.ReportingLines.RemoveRange(todayLines);

        var oldActiveLines = allLines
            .Where(r => r.EffectiveFrom < today && (r.EffectiveTo == null || r.EffectiveTo >= today))
            .ToList();

        foreach (var line in oldActiveLines)
            line.EffectiveTo = today.AddDays(-1);

        var activeLine = oldActiveLines
            .OrderByDescending(r => r.EffectiveFrom)
            .ThenByDescending(r => r.Id)
            .FirstOrDefault();

        var middleId = NormalizeManagerId(request.MiddleManagerId ?? activeLine?.MiddleManagerId);
        var seniorId = NormalizeManagerId(request.SeniorManagerId ?? activeLine?.SeniorManagerId);

        if (middleId.HasValue || seniorId.HasValue)
        {
            _db.ReportingLines.Add(new ReportingLine
            {
                EmployeeId = request.EmployeeId,
                MiddleManagerId = middleId,
                SeniorManagerId = seniorId,
                EffectiveFrom = today,
                EffectiveTo = null
            });
        }

        await _db.SaveChangesAsync(cancellationToken);

        if (seniorId.HasValue)
            ApproverPermissionEnsurer.EnsureForSeniorManager(_db, seniorId.Value);

        return (true, "Phân công thành công.");
    }

    // Filtering is done in the EF query above; no post-filter needed.

    private static int? NormalizeManagerId(int? id) => id is > 0 ? id : null;

    private static string? FormatManagerDisplayName(User? user)
    {
        if (user == null)
            return null;

        if (!string.IsNullOrWhiteSpace(user.FullName))
            return user.FullName;

        return string.IsNullOrWhiteSpace(user.Username) ? null : user.Username;
    }

    private static bool CanAssignManagers(List<string> currentRoles) =>
        currentRoles.Contains(RoleConstants.Admin);

    private Task<(bool Allowed, string Message, ReportingLine? ExistingLine)> ValidateAssignmentPermissionAsync(
        int employeeId,
        int currentUserId,
        List<string> currentRoles,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        if (!currentRoles.Contains(RoleConstants.Admin))
            return Task.FromResult<(bool, string, ReportingLine?)>(
                (false, "Chỉ Admin mới được phân công QLTT / QLCC.", null));

        return Task.FromResult<(bool, string, ReportingLine?)>((true, string.Empty, null));
    }
}
