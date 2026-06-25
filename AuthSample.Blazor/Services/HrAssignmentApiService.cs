using AuthSample.Blazor.Models;
using System.Net.Http.Json;

namespace AuthSample.Blazor.Services;

public interface IHrAssignmentApiService
{
    Task<List<HrEmployeeAssignmentDto>> GetEmployeesAsync(string scope = "mine", bool refresh = false);
    Task<List<HrUserOptionDto>> GetHrUsersAsync();
    Task<(bool IsSuccess, string? ErrorMessage)> AssignEmployeeAsync(HrAssignEmployeeRequest request);
    Task<HrAssignmentDto?> GetMyHrAsync();
}

public sealed class HrAssignmentApiService : IHrAssignmentApiService
{
    private readonly HttpClient _httpClient;

    public HrAssignmentApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<HrEmployeeAssignmentDto>> GetEmployeesAsync(string scope = "mine", bool refresh = false)
    {
        try
        {
            var url = $"api/hr-assignments/employees?scope={Uri.EscapeDataString(scope)}";
            if (refresh) url += $"&_={DateTime.Now.Ticks}";
            return await _httpClient.GetFromJsonAsync<List<HrEmployeeAssignmentDto>>(url) ?? new();
        }
        catch
        {
            return new();
        }
    }

    public async Task<List<HrUserOptionDto>> GetHrUsersAsync()
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<List<HrUserOptionDto>>("api/hr-assignments/hr-users") ?? new();
        }
        catch
        {
            return new();
        }
    }

    public async Task<(bool IsSuccess, string? ErrorMessage)> AssignEmployeeAsync(HrAssignEmployeeRequest request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("api/hr-assignments/assign", request);
            if (response.IsSuccessStatusCode)
                return (true, null);

            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            return (false, error?.Message ?? "Thao tác thất bại.");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối API: {ex.Message}");
        }
    }

    public async Task<HrAssignmentDto?> GetMyHrAsync()
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<HrAssignmentDto>("api/hr-assignments/my-hr");
        }
        catch
        {
            return null;
        }
    }
}

