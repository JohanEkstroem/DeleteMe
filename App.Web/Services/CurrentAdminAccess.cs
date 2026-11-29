using System.Security.Claims;
using App.Application.Administration;

namespace App.Web.Services;

public sealed class CurrentAdminAccess(IHttpContextAccessor httpContextAccessor)
    : IAdminAccess
{
    public Task<string> RequireAdminUserIdAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = httpContextAccessor.HttpContext?.User
            ?? throw new InvalidOperationException("No active HTTP request is available.");
        if (!user.IsInRole("Admin"))
        {
            throw new UnauthorizedAccessException("Administratörsbehörighet krävs.");
        }

        return Task.FromResult(user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The authenticated administrator has no identifier."));
    }
}
