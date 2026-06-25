using AuthSample.Api.Models;
using AuthSample.Api.Controllers;

namespace AuthSample.Api.Services;

public interface IDepartmentService
{
    Task<IEnumerable<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken);
    Task<DepartmentDto?> GetDepartmentAsync(int id, CancellationToken cancellationToken);
    Task<(bool Success, string Message, int? DepartmentId)> CreateDepartmentAsync(CreateDepartmentRequest request, CancellationToken cancellationToken);
    Task<(bool Success, string Message)> UpdateDepartmentAsync(int id, UpdateDepartmentRequest request, CancellationToken cancellationToken);
    Task<(bool Success, string Message)> DeleteDepartmentAsync(int id, CancellationToken cancellationToken);
}
