using AuthSample.Api.Data;
using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSample.Api.Services;

public sealed class HrAssignmentService : IHrAssignmentService
{
    private readonly ApplicationDbContext _db;

    public HrAssignmentService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<HrUserOptionDto>> GetHrUsersAsync(CancellationToken cancellationToken)
    {
        return await _db.Users
            .AsNoTracking()
            .Where(u => u.Roles.Any(r => r.Name == RoleConstants.HR))
            .OrderBy(u => u.FullName)
            .Select(u => new HrUserOptionDto
            {
                Id = u.Id,
                FullName = u.FullName,
                EmployeeCode = u.EmployeeCode
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<List<HrEmployeeAssignmentDto>> GetEmployeesAsync(string scope, int currentUserId, List<string> currentRoles, CancellationToken cancellationToken)
    {
        var isAdmin = currentRoles.Contains(RoleConstants.Admin);
        var isHr = currentRoles.Contains(RoleConstants.HR);
        var today = DateOnly.FromDateTime(DateTime.Today);

        // 1. Base query for users in the Employee role
        var employeeQuery = _db.Users
            .AsNoTracking()
            .Where(u => u.Roles.Any(r => r.Name == RoleConstants.Employee));

        // 2. Projected query to avoid pulling the whole table in memory
        var projectedQuery = employeeQuery.Select(e => new
        {
            Employee = e,
            DepartmentName = e.Department != null ? e.Department.Name : null,
            ReportingLine = _db.ReportingLines
                .Where(r => r.EmployeeId == e.Id && r.EffectiveFrom <= today && (r.EffectiveTo == null || r.EffectiveTo >= today))
                .OrderByDescending(r => r.EffectiveFrom)
                .ThenByDescending(r => r.Id)
                .Select(r => new 
                { 
                    r.MiddleManagerId, 
                    r.SeniorManagerId, 
                    ManagerName = r.MiddleManager != null ? (r.MiddleManager.FullName != "" ? r.MiddleManager.FullName : r.MiddleManager.Username) : null 
                })
                .FirstOrDefault(),
            HrAssignment = _db.HrAssignments
                .Where(a => a.EmployeeId == e.Id && a.ScopeType == ScopeTypes.Employee && a.HrUserId != 0 && a.EffectiveTo == null)
                .OrderByDescending(a => a.EffectiveFrom)
                .Select(a => new 
                { 
                    a.Id, 
                    a.HrUserId, 
                    HrName = a.HrUser != null ? (a.HrUser.FullName != "" ? a.HrUser.FullName : a.HrUser.Username) : null, 
                    a.EffectiveFrom 
                })
                .FirstOrDefault()
        });

        // 3. Apply role and scope filters server-side
        if (!isAdmin)
        {
            if (scope == "mine")
            {
                projectedQuery = projectedQuery.Where(p => 
                    (p.HrAssignment != null && p.HrAssignment.HrUserId == currentUserId) || 
                    (p.ReportingLine != null && (p.ReportingLine.MiddleManagerId == currentUserId || p.ReportingLine.SeniorManagerId == currentUserId))
                );
            }
            else if (!isHr)
            {
                projectedQuery = projectedQuery.Where(p => 
                    p.ReportingLine != null && (p.ReportingLine.MiddleManagerId == currentUserId || p.ReportingLine.SeniorManagerId == currentUserId)
                );
            }
        }
        else
        {
            projectedQuery = scope switch
            {
                "assigned" => projectedQuery.Where(p => p.ReportingLine != null && p.ReportingLine.MiddleManagerId != null),
                "unassigned" => projectedQuery.Where(p => p.ReportingLine == null || p.ReportingLine.MiddleManagerId == null),
                _ => projectedQuery
            };
        }

        // 4. Fetch the sorted projected list
        var list = await projectedQuery
            .OrderBy(p => p.Employee.FullName)
            .ToListAsync(cancellationToken);

        // 5. Map to DTOs
        return list.Select(p => new HrEmployeeAssignmentDto
        {
            EmployeeId = p.Employee.Id,
            EmployeeCode = string.IsNullOrWhiteSpace(p.Employee.EmployeeCode) ? p.Employee.Username : p.Employee.EmployeeCode,
            EmployeeName = string.IsNullOrWhiteSpace(p.Employee.FullName) ? p.Employee.Username : p.Employee.FullName,
            Title = string.IsNullOrWhiteSpace(p.Employee.Title) ? "-" : p.Employee.Title,
            DepartmentName = p.DepartmentName ?? "-",
            AssignmentId = p.HrAssignment?.Id,
            HrUserId = p.HrAssignment != null && p.HrAssignment.HrUserId != 0 ? p.HrAssignment.HrUserId : null,
            EffectiveFrom = p.HrAssignment?.EffectiveFrom,
            HrName = p.HrAssignment?.HrName ?? "-",
            DirectManagerName = p.ReportingLine?.ManagerName ?? "-"
        }).ToList();
    }

    public async Task<HrAssignmentDto?> GetMyHrAsync(int currentUserId, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var assignment = await _db.HrAssignments
            .AsNoTracking()
            .Include(a => a.HrUser)
            .Where(a => a.ScopeType == ScopeTypes.Employee
                        && a.EmployeeId == currentUserId
                        && a.HrUserId != 0
                        && a.EffectiveFrom <= today
                        && (a.EffectiveTo == null || a.EffectiveTo >= today))
            .OrderByDescending(a => a.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);

        var reportingLine = await _db.ReportingLines
            .AsNoTracking()
            .Include(r => r.MiddleManager)
            .Include(r => r.SeniorManager)
            .Where(r => r.EmployeeId == currentUserId && r.EffectiveFrom <= today && (r.EffectiveTo == null || r.EffectiveTo >= today))
            .OrderByDescending(r => r.EffectiveFrom)
            .ThenByDescending(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (assignment == null && reportingLine == null)
            return null;

        string? hrName = null;
        if (assignment != null)
        {
            hrName = assignment.HrUser?.FullName;
            if (string.IsNullOrWhiteSpace(hrName))
                hrName = assignment.HrUser?.Username;
        }

        return new HrAssignmentDto
        {
            Id = assignment?.Id ?? 0,
            HrUserId = assignment?.HrUserId is > 0 ? assignment.HrUserId : null,
            HrName = hrName,
            DirectManagerName = reportingLine?.MiddleManager?.FullName ?? reportingLine?.MiddleManager?.Username ?? "-",
            SeniorManagerName = reportingLine?.SeniorManagerId is > 0
                ? (reportingLine.SeniorManager?.FullName
                   ?? reportingLine.SeniorManager?.Username
                   ?? "-")
                : "-",
            EffectiveFrom = assignment?.EffectiveFrom
        };
    }

    public async Task<(bool Success, string Message)> AssignEmployeeAsync(HrAssignEmployeeRequest request, int currentUserId, List<string> currentRoles, CancellationToken cancellationToken)
    {
        if (request.EmployeeId <= 0)
            return (false, "EmployeeId không hợp lệ.");

        var isAdmin = currentRoles.Contains(RoleConstants.Admin);

        var today = DateOnly.FromDateTime(DateTime.Today);

        var employeeExists = await _db.Users.AnyAsync(u => u.Id == request.EmployeeId, cancellationToken);
        if (!employeeExists)
            return (false, "Không tìm thấy nhân viên.");

        int? targetHrId = request.HrUserId;

        // HR thường chỉ được tự gán nhân viên cho chính mình
        if (!isAdmin)
            targetHrId = currentUserId;

        // Validate HR user if assigning
        if (targetHrId.HasValue)
        {
            var hrUser = await _db.Users
                .Include(u => u.Roles)
                .FirstOrDefaultAsync(u => u.Id == targetHrId.Value, cancellationToken);
            if (hrUser == null || !hrUser.Roles.Any(r => r.Name == RoleConstants.HR))
                return (false, "HrUserId không hợp lệ (không phải HR).");
        }

        // Bước 1: Lấy TẤT CẢ các assignment cho employee này
        var allAssignments = await _db.HrAssignments
            .Where(a => a.ScopeType == ScopeTypes.Employee && a.EmployeeId == request.EmployeeId)
            .ToListAsync(cancellationToken);

        // Bước 2: Xóa tất cả các assignment được tạo hôm nay
        var todayAssignments = allAssignments.Where(a => a.EffectiveFrom == today).ToList();
        _db.HrAssignments.RemoveRange(todayAssignments);

        // Bước 3: Đóng tất cả các assignment cũ hơn mà vẫn đang active
        var oldActiveAssignments = allAssignments.Where(a => a.EffectiveFrom < today && (a.EffectiveTo == null || a.EffectiveTo >= today)).ToList();
        foreach (var a in oldActiveAssignments)
        {
            a.EffectiveTo = today.AddDays(-1);
        }

        // Bước 4: Tạo đúng 1 assignment mới nếu có targetHrId
        if (targetHrId.HasValue)
        {
            var assignment = new AuthSample.Api.Models.HrAssignment
            {
                HrUserId = targetHrId.Value,
                ScopeType = ScopeTypes.Employee,
                EmployeeId = request.EmployeeId,
                EffectiveFrom = today,
                EffectiveTo = null,
                Note = request.Note,
                CreatedBy = currentUserId,
                CreatedAt = DateTime.UtcNow
            };
            _db.HrAssignments.Add(assignment);
            await _db.SaveChangesAsync(cancellationToken);
            return (true, "Gán HR phụ trách thành công.");
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (true, "Đã huỷ gán HR phụ trách.");
    }

}
