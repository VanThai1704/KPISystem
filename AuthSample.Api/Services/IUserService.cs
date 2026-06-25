using AuthSample.Api.Data;
using AuthSample.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AuthSample.Api.Services;

public interface IUserService
{
    Task<IEnumerable<UserDto>> GetUsersAsync(CancellationToken cancellationToken);
    Task<UserAccountEditDto?> GetUserAccountForEditAsync(int userId, CancellationToken cancellationToken);
    Task<IEnumerable<RoleDto>> GetRolesAsync(CancellationToken cancellationToken);
    Task<IEnumerable<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken);
    Task<List<string>> GetUserRolesAsync(int userId, CancellationToken cancellationToken);
    Task<ServiceResult> CreateUserAsync(CreateUserRequest request, List<string> currentUserRoles, CancellationToken cancellationToken);
    Task<ServiceResult> UpdateUserAsync(int userId, UpdateUserRequest request, List<string> currentUserRoles, CancellationToken cancellationToken);
    Task<ServiceResult> DeleteUserAsync(int userId, string? currentUserId, List<string> currentUserRoles, CancellationToken cancellationToken);
}
