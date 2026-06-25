using AuthSample.Blazor.Models;
using System.Net.Http.Json;

namespace AuthSample.Blazor.Services;

public interface IReportingLineApiService
{
    Task<List<ReportingLineEmployeeDto>> GetNhanVienAssignmentsAsync(string scope = "all", bool refresh = false);
    Task<List<ReportingLineEmployeeDto>> GetQlCapTrungAssignmentsAsync(string scope = "all", bool refresh = false);
    Task<List<ReportingLineEmployeeDto>> GetQlCapCaoAssignmentsAsync(string scope = "all", bool refresh = false);
    Task<List<ManagerOptionDto>> GetManagerOptionsAsync(string roleName);
    Task<(bool Success, string Message)> AssignManagerAsync(AssignManagerRequest request);
}

public class ReportingLineApiService : IReportingLineApiService
{
    private readonly HttpClient _httpClient;

    public ReportingLineApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<List<ReportingLineEmployeeDto>> GetNhanVienAssignmentsAsync(string scope = "all", bool refresh = false) =>
        GetAssignmentsAsync("nhan-vien", scope, refresh);

    public Task<List<ReportingLineEmployeeDto>> GetQlCapTrungAssignmentsAsync(string scope = "all", bool refresh = false) =>
        GetAssignmentsAsync("ql-cap-trung", scope, refresh);

    public Task<List<ReportingLineEmployeeDto>> GetQlCapCaoAssignmentsAsync(string scope = "all", bool refresh = false) =>
        GetAssignmentsAsync("ql-cap-cao", scope, refresh);

    private async Task<List<ReportingLineEmployeeDto>> GetAssignmentsAsync(string route, string scope, bool refresh)
    {
        var url = $"api/reporting-lines/{route}?scope={Uri.EscapeDataString(scope)}";
        if (refresh) url += $"&_={DateTime.Now.Ticks}";
        return await _httpClient.GetFromJsonAsync<List<ReportingLineEmployeeDto>>(url) ?? new();
    }

    public async Task<List<ManagerOptionDto>> GetManagerOptionsAsync(string roleName)
    {
        var response = await _httpClient.GetAsync($"api/reporting-lines/managers/{roleName}");
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException(
                $"Response status code does not indicate success: {(int)response.StatusCode} ({response.ReasonPhrase}). {body}");
        }

        return await response.Content.ReadFromJsonAsync<List<ManagerOptionDto>>() ?? new();
    }

    public async Task<(bool Success, string Message)> AssignManagerAsync(AssignManagerRequest request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("api/reporting-lines/assign", request);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ApiResponse>();
                return (true, result?.Message ?? "Phân công thành công.");
            }

            var error = await response.Content.ReadFromJsonAsync<ApiResponse>();
            return (false, error?.Message ?? "Lỗi phân công.");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    private class ApiResponse
    {
        public string Message { get; set; } = string.Empty;
    }
}
