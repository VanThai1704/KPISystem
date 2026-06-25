using System.Net.Http.Json;
using System.Text.Json;
using AuthSample.Blazor.Auth;
using AuthSample.Blazor.Models;

namespace AuthSample.Blazor.Services;

public interface IAuthApiService
{
    Task<(bool IsSuccess, string? ErrorMessage)> LoginAsync(LoginViewModel model);
}

public sealed class AuthApiService : IAuthApiService
{
    private static readonly JsonSerializerOptions LoginJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly TokenStorageService _tokenStorageService;
    private readonly JwtAuthenticationStateProvider _authStateProvider;

    public AuthApiService(HttpClient httpClient, TokenStorageService tokenStorageService, JwtAuthenticationStateProvider authStateProvider)
    {
        _httpClient = httpClient;
        _tokenStorageService = tokenStorageService;
        _authStateProvider = authStateProvider;
    }

    public async Task<(bool IsSuccess, string? ErrorMessage)> LoginAsync(LoginViewModel model)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("login", model);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResponse>(LoginJsonOptions);
                if (result is not null && !string.IsNullOrEmpty(result.AccessToken))
                {
                    await _tokenStorageService.SetTokenAsync(result.AccessToken);
                    await _authStateProvider.MarkUserAsAuthenticatedAsync(result.AccessToken);
                    return (true, null);
                }
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                return (false, "Tên đăng nhập hoặc mật khẩu không chính xác.");
            }
            
            return (false, "Lỗi đăng nhập.");
        }
        catch
        {
            return (false, "Không thể kết nối đến máy chủ.");
        }
    }
}
