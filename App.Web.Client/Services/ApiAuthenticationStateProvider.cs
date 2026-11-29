using System.Security.Claims;
using System.Net.Http.Json;
using App.Contracts.Authentication;
using Microsoft.AspNetCore.Components.Authorization;

namespace App.Web.Client.Services;

public sealed class ApiAuthenticationStateProvider(HttpClient http) : AuthenticationStateProvider
{
    private AuthenticationState? currentState;

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (currentState is not null) return currentState;
        return await RefreshAsync(notify: false);
    }

    public async Task<AuthenticationState> RefreshAsync(bool notify = true)
    {
        AuthenticationResponse response;
        try
        {
            response = await http.GetFromJsonAsync<AuthenticationResponse>("api/authentication")
                ?? new AuthenticationResponse(false, null, null, []);
        }
        catch (HttpRequestException)
        {
            response = new AuthenticationResponse(false, null, null, []);
        }

        var claims = new List<Claim>();
        if (response.IsAuthenticated)
        {
            if (response.UserId is not null) claims.Add(new Claim(ClaimTypes.NameIdentifier, response.UserId));
            if (response.Email is not null)
            {
                claims.Add(new Claim(ClaimTypes.Name, response.Email));
                claims.Add(new Claim(ClaimTypes.Email, response.Email));
            }
            claims.AddRange(response.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
        }

        currentState = new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(
            claims, response.IsAuthenticated ? "TaskMaster.Api" : null)));
        if (notify) NotifyAuthenticationStateChanged(Task.FromResult(currentState));
        return currentState;
    }
}
