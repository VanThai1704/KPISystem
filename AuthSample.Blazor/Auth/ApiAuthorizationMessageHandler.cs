using System.Net.Http.Headers;

namespace AuthSample.Blazor.Auth;

public sealed class ApiAuthorizationMessageHandler : DelegatingHandler
{
    private readonly JwtAuthenticationStateProvider _authenticationStateProvider;

    public ApiAuthorizationMessageHandler(JwtAuthenticationStateProvider authenticationStateProvider)
    {
        _authenticationStateProvider = authenticationStateProvider;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await _authenticationStateProvider.GetTokenAsync();

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
