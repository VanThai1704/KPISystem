using AuthSample.Api.Data;
using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AuthSample.Api.Services;

public sealed class UserService : IUserService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly KpiLookupCache _cache;
    private readonly ILogger<UserService> _logger;

    public UserService(ApplicationDbContext dbContext, IPasswordHasher passwordHasher, KpiLookupCache cache, ILogger<UserService> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _cache = cache;
        _logger = logger;
    }

    public async Task<IEnumerable<UserDto>> GetUsersAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => new UserDto
            {
                Id = u.Id,
                Username = u.Username,
                FullName = u.FullName,
                EmployeeCode = u.EmployeeCode,
                Email = u.Email,
                DepartmentId = u.DepartmentId,
                DepartmentName = u.Department != null ? u.Department.Name : null,
                Title = u.Title,
                Roles = u.Roles.Select(r => r.Name).ToList(),
                CreatedAtUtc = u.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<UserAccountEditDto?> GetUserAccountForEditAsync(int userId, CancellationToken cancellationToken)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserAccountEditDto
            {
                Id = u.Id,
                Username = u.Username,
                FullName = u.FullName,
                EmployeeCode = u.EmployeeCode,
                Email = u.Email,
                DepartmentId = u.DepartmentId,
                Title = u.Title,
                Roles = u.Roles.Select(r => r.Name).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IEnumerable<RoleDto>> GetRolesAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Roles
            .OrderBy(r => r.Id)
            .Select(r => new RoleDto
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description,
                UserCount = r.Users.Count
            })
            .ToListAsync(cancellationToken);
    }

    public Task<IEnumerable<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken) =>
        _cache.GetOrLoadAsync(KpiLookupCache.DepartmentsAllKey, () => LoadDepartmentsAsync(cancellationToken));

    private async Task<IEnumerable<DepartmentDto>> LoadDepartmentsAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto
            {
                Id = d.Id,
                Name = d.Name,
                ParentId = d.ParentId,
                ParentName = d.Parent != null ? d.Parent.Name : null,
                ChildrenCount = d.Children.Count,
                UserCount = d.Users.Count,
                CreatedAt = d.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<List<string>> GetUserRolesAsync(int userId, CancellationToken cancellationToken)
    {
        return await _dbContext.Users
            .Where(u => u.Id == userId)
            .SelectMany(u => u.Roles)
            .Select(r => r.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult> CreateUserAsync(CreateUserRequest request, List<string> currentUserRoles, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Password))
        {
            return ServiceResult.Failure("Mật khẩu không được để trống.", ErrorTypes.BadRequest);
        }

        var normalizedUsername = request.Username.Trim();
        var exists = await _dbContext.Users.AnyAsync(u => u.Username == normalizedUsername, cancellationToken);
        if (exists)
        {
            return ServiceResult.Failure($"Username '{request.Username}' đã tồn tại.", ErrorTypes.Conflict);
        }

        var roles = await _dbContext.Roles.Where(r => request.RoleIds.Contains(r.Id)).ToListAsync(cancellationToken);
        if (roles.Count != request.RoleIds.Count)
        {
            return ServiceResult.Failure("Một hoặc nhiều RoleId không hợp lệ.", ErrorTypes.BadRequest);
        }

        var user = new User
        {
            Username = normalizedUsername,
            PasswordHash = _passwordHasher.Hash(request.Password),
            FullName = request.FullName,
            EmployeeCode = request.EmployeeCode,
            Email = request.Email,
            DepartmentId = request.DepartmentId,
            Title = request.Title,
            Roles = roles,
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success(user.Id, user.Username);
    }

    public async Task<ServiceResult> UpdateUserAsync(int userId, UpdateUserRequest request, List<string> currentUserRoles, CancellationToken cancellationToken)
    {
        var user = await _dbContext.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return ServiceResult.Failure("Không tìm thấy người dùng.", ErrorTypes.NotFound);
        }

        if (!string.IsNullOrWhiteSpace(request.Username) && request.Username.Trim() != user.Username)
        {
            var normalizedUsername = request.Username.Trim();
            var exists = await _dbContext.Users.AnyAsync(u => u.Username == normalizedUsername, cancellationToken);
            if (exists)
            {
                return ServiceResult.Failure($"Username '{request.Username}' đã tồn tại.", ErrorTypes.Conflict);
            }
            user.Username = normalizedUsername;
        }

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            user.PasswordHash = _passwordHasher.Hash(request.Password);
        }

        if (request.FullName != null)
            user.FullName = request.FullName;
        if (request.EmployeeCode != null)
            user.EmployeeCode = string.IsNullOrWhiteSpace(request.EmployeeCode) ? null : request.EmployeeCode;
        if (request.Email != null)
            user.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email;

        user.DepartmentId = request.DepartmentId;

        if (request.Title != null)
            user.Title = string.IsNullOrWhiteSpace(request.Title) ? null : request.Title;

        user.UpdatedAt = DateTime.UtcNow;

        if (request.RoleIds != null)
        {
            var roles = await _dbContext.Roles.Where(r => request.RoleIds.Contains(r.Id)).ToListAsync(cancellationToken);
            if (roles.Count != request.RoleIds.Count)
            {
                return ServiceResult.Failure("Một hoặc nhiều RoleId không hợp lệ.", ErrorTypes.BadRequest);
            }

            user.Roles.Clear();
            foreach (var role in roles)
            {
                user.Roles.Add(role);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success(user.Id, user.Username);
    }

    public async Task<ServiceResult> DeleteUserAsync(int userId, string? currentUserId, List<string> currentUserRoles, CancellationToken cancellationToken)
    {
        var user = await _dbContext.Users.FindAsync(new object[] { userId }, cancellationToken);
        if (user is null)
        {
            return ServiceResult.Failure("Không tìm thấy người dùng.", ErrorTypes.NotFound);
        }

        if (currentUserId == userId.ToString())
        {
            return ServiceResult.Failure("Không thể xóa chính tài khoản đang đăng nhập.", ErrorTypes.BadRequest);
        }

        var hasAdminRole = await _dbContext.Users
            .Where(u => u.Id == userId)
            .SelectMany(u => u.Roles)
            .AnyAsync(r => r.Name == RoleConstants.Admin, cancellationToken);

        if (hasAdminRole)
        {
            return ServiceResult.Failure("Không thể xóa tài khoản Quản trị viên khác.", ErrorTypes.Forbidden);
        }

        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var hrAssignments = await _dbContext.HrAssignments.Where(h => h.EmployeeId == userId || h.HrUserId == userId).ToListAsync(cancellationToken);
            _dbContext.HrAssignments.RemoveRange(hrAssignments);

            // Reassign CreatedBy in HrAssignments that were created by the user being deleted
            if (int.TryParse(currentUserId, out var parsedCurrentUserId))
            {
                var createdAssignments = await _dbContext.HrAssignments.Where(h => h.CreatedBy == userId).ToListAsync(cancellationToken);
                foreach (var assignment in createdAssignments)
                {
                    assignment.CreatedBy = parsedCurrentUserId;
                }
            }

            var reportingLines = await _dbContext.ReportingLines.Where(r => r.EmployeeId == userId || r.MiddleManagerId == userId || r.SeniorManagerId == userId).ToListAsync(cancellationToken);
            _dbContext.ReportingLines.RemoveRange(reportingLines);

            var approverPermissions = await _dbContext.ApproverPermissions.Where(a => a.UserId == userId).ToListAsync(cancellationToken);
            _dbContext.ApproverPermissions.RemoveRange(approverPermissions);

            // Delete AuditLogs where the user being deleted is the actor
            var actorAuditLogs = await _dbContext.AuditLogs.Where(a => a.ActorId == userId).ToListAsync(cancellationToken);
            _dbContext.AuditLogs.RemoveRange(actorAuditLogs);

            var evaluationSteps = await _dbContext.EvaluationSteps.Where(s => s.AssigneeId == userId).ToListAsync(cancellationToken);
            foreach (var step in evaluationSteps)
            {
                step.AssigneeId = null;
            }

            var evaluations = await _dbContext.Evaluations.Where(e => e.EvaluateeId == userId).ToListAsync(cancellationToken);
            if (evaluations.Any())
            {
                var evaluationIds = evaluations.Select(e => e.Id).ToList();
                var criteriaScores = await _dbContext.CriteriaScores.Where(c => evaluationIds.Contains(c.EvaluationId)).ToListAsync(cancellationToken);
                _dbContext.CriteriaScores.RemoveRange(criteriaScores);
                _dbContext.Evaluations.RemoveRange(evaluations);
            }

            _dbContext.Users.Remove(user);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return ServiceResult.Success(userId, user.Username);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Lỗi khi xóa người dùng Id={UserId}", userId);
            return ServiceResult.Failure("Lỗi hệ thống khi xóa người dùng. Vui lòng thử lại sau.", ErrorTypes.InternalServerError);
        }
    }
}
