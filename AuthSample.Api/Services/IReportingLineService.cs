using AuthSample.Api.Models;

namespace AuthSample.Api.Services;

public interface IReportingLineService
{
    Task<List<ReportingLineEmployeeDto>> GetNhanVienAssignmentsAsync(
        string scope,
        int currentUserId,
        List<string> currentRoles,
        CancellationToken cancellationToken = default);

    Task<List<ReportingLineEmployeeDto>> GetQlCapTrungAssignmentsAsync(
        string scope,
        int currentUserId,
        List<string> currentRoles,
        CancellationToken cancellationToken = default);

    Task<List<ReportingLineEmployeeDto>> GetQlCapCaoAssignmentsAsync(
        string scope,
        int currentUserId,
        List<string> currentRoles,
        CancellationToken cancellationToken = default);
    Task<List<ManagerOptionDto>> GetManagerOptionsAsync(string managerRole, CancellationToken cancellationToken = default);
    Task<(bool Success, string Message)> AssignManagerAsync(AssignManagerRequest request, int currentUserId, List<string> currentRoles, CancellationToken cancellationToken = default);
}
