using Microsoft.JSInterop;

namespace AuthSample.Blazor.Auth;

public sealed class TokenStorageService
{
    private const string TokenKey = "auth_token";
    private readonly IJSRuntime _jsRuntime;

    public TokenStorageService(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public ValueTask SetTokenAsync(string token)
    {
        return _jsRuntime.InvokeVoidAsync("authStorage.setToken", TokenKey, token);
    }

    public async ValueTask<string?> GetTokenAsync()
    {
        try
        {
            return await _jsRuntime.InvokeAsync<string?>("authStorage.getToken", TokenKey);
        }
        catch (JSException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    public ValueTask RemoveTokenAsync()
    {
        return _jsRuntime.InvokeVoidAsync("authStorage.removeToken", TokenKey);
    }
}
