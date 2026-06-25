using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;

namespace AuthSample.Blazor.Auth;

public sealed class JwtAuthenticationStateProvider : AuthenticationStateProvider
{
    private static readonly AuthenticationState Anonymous =
        new(new ClaimsPrincipal(new ClaimsIdentity()));

    private readonly TokenStorageService _tokenStorageService;

    public JwtAuthenticationStateProvider(TokenStorageService tokenStorageService)
    {
        _tokenStorageService = tokenStorageService;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        try
        {
            var token = await _tokenStorageService.GetTokenAsync();

            if (string.IsNullOrWhiteSpace(token))
            {
                return Anonymous;
            }

            var identity = CreateIdentityFromToken(token);
            return new AuthenticationState(new ClaimsPrincipal(identity));
        }
        catch
        {
            return Anonymous;
        }
    }

    public async Task MarkUserAsAuthenticatedAsync(string token)
    {
        await _tokenStorageService.SetTokenAsync(token);
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public async Task MarkUserAsLoggedOutAsync()
    {
        await _tokenStorageService.RemoveTokenAsync();
        NotifyAuthenticationStateChanged(Task.FromResult(Anonymous));
    }

    public async Task<string?> GetTokenAsync()
    {
        return await _tokenStorageService.GetTokenAsync();
    }

    private static ClaimsIdentity CreateIdentityFromToken(string token)
    {
        var parts = token.Split('.');

        if (parts.Length < 2)
        {
            return new ClaimsIdentity();
        }

        Dictionary<string, JsonElement>? payload;
        try
        {
            var jsonBytes = ParseBase64WithoutPadding(parts[1]);
            payload = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(jsonBytes);
        }
        catch
        {
            return new ClaimsIdentity();
        }

        if (payload is null)
        {
            return new ClaimsIdentity();
        }

        if (payload.TryGetValue("exp", out var expElement)
            && expElement.TryGetInt64(out var expSeconds)
            && DateTimeOffset.FromUnixTimeSeconds(expSeconds) <= DateTimeOffset.UtcNow)
        {
            return new ClaimsIdentity();
        }

        var claims = new List<Claim>();

        foreach (var pair in payload)
        {
            var claimType = pair.Key;
            if (claimType is "role" or "roles"
                || claimType.EndsWith("/role", StringComparison.OrdinalIgnoreCase))
            {
                claimType = ClaimTypes.Role;
            }
            else if (claimType == "unique_name")
                claimType = "login_name";
            else if (claimType == "name")
                claimType = ClaimTypes.Name;

            if (pair.Value.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in pair.Value.EnumerateArray())
                {
                    claims.Add(new Claim(claimType, item.ToString()));
                }

                continue;
            }

            claims.Add(new Claim(claimType, pair.Value.ToString()));
        }

        if (claims.Count == 0)
        {
            return new ClaimsIdentity();
        }

        return new ClaimsIdentity(claims, "jwt");
    }

    private static byte[] ParseBase64WithoutPadding(string value)
    {
        value = value.Replace('-', '+').Replace('_', '/');

        switch (value.Length % 4)
        {
            case 2:
                value += "==";
                break;
            case 3:
                value += "=";
                break;
        }

        return Convert.FromBase64String(value);
    }
}
