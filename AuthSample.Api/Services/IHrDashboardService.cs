using AuthSample.Api.Dtos;

namespace AuthSample.Api.Services;

public interface IHrDashboardService
{
    Task<HrDashboardDto> GetDashboardAsync(
        int userId,
        IReadOnlyList<string> userRoles,
        int? periodId,
        int? departmentId,
        string? targetRole = null,
        CancellationToken cancellationToken = default);

    Task<byte[]> ExportExcelAsync(
        int userId,
        IReadOnlyList<string> userRoles,
        int? periodId,
        int? departmentId,
        string? targetRole = null,
        CancellationToken cancellationToken = default);
}
