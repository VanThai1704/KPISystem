using AuthSample.Api.Models;

namespace AuthSample.Api.Services;

public interface IHrAssignmentService
{
    Task<List<HrUserOptionDto>> GetHrUsersAsync(CancellationToken cancellationToken);
    Task<List<HrEmployeeAssignmentDto>> GetEmployeesAsync(string scope, int currentUserId, List<string> currentRoles, CancellationToken cancellationToken);
    Task<HrAssignmentDto?> GetMyHrAsync(int currentUserId, CancellationToken cancellationToken);
    Task<(bool Success, string Message)> AssignEmployeeAsync(HrAssignEmployeeRequest request, int currentUserId, List<string> currentRoles, CancellationToken cancellationToken);
}
