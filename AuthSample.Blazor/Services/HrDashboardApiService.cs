using AuthSample.Blazor.Models;
using System.Net.Http.Json;

namespace AuthSample.Blazor.Services;

public interface IHrDashboardApiService
{
    Task<HrDashboardDto?> GetDashboardAsync(int? periodId, int? departmentId, string? targetRole = null);
    Task<byte[]?> ExportExcelAsync(int? periodId, int? departmentId, string? targetRole = null);
}

public sealed class HrDashboardApiService : IHrDashboardApiService
{
    private readonly HttpClient _httpClient;

    public HrDashboardApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<HrDashboardDto?> GetDashboardAsync(int? periodId, int? departmentId, string? targetRole = null)
    {
        var url = $"api/hr/dashboard{BuildQueryString(periodId, departmentId, targetRole)}";
        return await _httpClient.GetFromJsonAsync<HrDashboardDto>(url);
    }

    public async Task<byte[]?> ExportExcelAsync(int? periodId, int? departmentId, string? targetRole = null)
    {
        var url = $"api/hr/dashboard/export{BuildQueryString(periodId, departmentId, targetRole)}";
        return await _httpClient.GetByteArrayAsync(url);
    }

    private static string BuildQueryString(int? periodId, int? departmentId, string? targetRole)
    {
        var qs = new List<string>();
        if (periodId.HasValue)
            qs.Add($"periodId={periodId.Value}");
        if (departmentId.HasValue)
            qs.Add($"departmentId={departmentId.Value}");
        if (!string.IsNullOrEmpty(targetRole))
            qs.Add($"targetRole={Uri.EscapeDataString(targetRole)}");

        return qs.Count > 0 ? "?" + string.Join("&", qs) : "";
    }
}
