using System.Net.Http.Json;

namespace App.Web.Client.Services;

public sealed class AntiforgeryTokenService(HttpClient http)
{
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        var result = await http.GetFromJsonAsync<TokenResponse>(
            "api/security/antiforgery-token", cancellationToken)
            ?? throw new InvalidOperationException("The server did not return an antiforgery token.");
        http.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        http.DefaultRequestHeaders.Add("X-CSRF-TOKEN", result.RequestToken);
    }

    private sealed record TokenResponse(string RequestToken);
}
