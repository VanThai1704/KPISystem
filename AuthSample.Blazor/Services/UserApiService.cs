using AuthSample.Blazor.Models;
using System.Net.Http.Json;

namespace AuthSample.Blazor.Services;

public interface IUserApiService
{
    Task<List<UserDto>?> GetUsersAsync();
    Task<UserAccountEditDto?> GetUserAccountForEditAsync(int userId);
    Task<List<RoleDto>?> GetRolesAsync();
    Task<List<DepartmentDto>> GetDepartmentsAsync();
    Task<(bool IsSuccess, string? ErrorMessage)> CreateUserAsync(CreateUserRequest request);
    Task<(bool IsSuccess, string? ErrorMessage)> UpdateUserAsync(int id, UpdateUserRequest request);
    Task<(bool IsSuccess, string? ErrorMessage)> DeleteUserAsync(int id);
    Task<(bool IsSuccess, string? ErrorMessage)> CreateDepartmentAsync(CreateDepartmentRequest request);
    Task<(bool IsSuccess, string? ErrorMessage)> UpdateDepartmentAsync(int id, UpdateDepartmentRequest request);
    Task<(bool IsSuccess, string? ErrorMessage)> DeleteDepartmentAsync(int id);
}

public sealed class UserApiService : IUserApiService
{
    private readonly HttpClient _httpClient;

    public UserApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<UserDto>?> GetUsersAsync()
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<List<UserDto>>("api/users");
        }
        catch
        {
            return null;
        }
    }

    public async Task<UserAccountEditDto?> GetUserAccountForEditAsync(int userId)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<UserAccountEditDto>($"api/users/{userId}/account");
        }
        catch
        {
            return null;
        }
    }

    public async Task<List<RoleDto>?> GetRolesAsync()
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<List<RoleDto>>("api/roles");
        }
        catch
        {
            return null;
        }
    }

    public async Task<List<DepartmentDto>> GetDepartmentsAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<DepartmentDto>>("api/users/departments") ?? new();
    }

    public async Task<(bool IsSuccess, string? ErrorMessage)> CreateUserAsync(CreateUserRequest request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("api/users", request);
            if (response.IsSuccessStatusCode)
            {
                return (true, null);
            }

            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            return (false, error?.Message ?? "Thêm thất bại.");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối API: {ex.Message}");
        }
    }

    public async Task<(bool IsSuccess, string? ErrorMessage)> UpdateUserAsync(int id, UpdateUserRequest request)
    {
        try
        {
            var response = await _httpClient.PutAsJsonAsync($"api/users/{id}", request);
            if (response.IsSuccessStatusCode)
            {
                return (true, null);
            }

            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            return (false, error?.Message ?? "Cập nhật thất bại.");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối API: {ex.Message}");
        }
    }

    public async Task<(bool IsSuccess, string? ErrorMessage)> DeleteUserAsync(int id)
    {
        try
        {
            var response = await _httpClient.DeleteAsync($"api/users/{id}");
            if (response.IsSuccessStatusCode)
            {
                return (true, null);
            }

            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            return (false, error?.Message ?? "Xóa thất bại.");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối API: {ex.Message}");
        }
    }

    public async Task<(bool IsSuccess, string? ErrorMessage)> CreateDepartmentAsync(CreateDepartmentRequest request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("api/departments", request);
            if (response.IsSuccessStatusCode)
            {
                return (true, null);
            }

            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            return (false, error?.Message ?? "Thêm phòng ban thất bại.");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối API: {ex.Message}");
        }
    }

    public async Task<(bool IsSuccess, string? ErrorMessage)> UpdateDepartmentAsync(int id, UpdateDepartmentRequest request)
    {
        try
        {
            var response = await _httpClient.PutAsJsonAsync($"api/departments/{id}", request);
            if (response.IsSuccessStatusCode)
            {
                return (true, null);
            }

            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            return (false, error?.Message ?? "Cập nhật phòng ban thất bại.");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối API: {ex.Message}");
        }
    }

    public async Task<(bool IsSuccess, string? ErrorMessage)> DeleteDepartmentAsync(int id)
    {
        try
        {
            var response = await _httpClient.DeleteAsync($"api/departments/{id}");
            if (response.IsSuccessStatusCode)
            {
                return (true, null);
            }

            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            return (false, error?.Message ?? "Xóa phòng ban thất bại.");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối API: {ex.Message}");
        }
    }
}
