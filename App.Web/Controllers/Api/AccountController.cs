using System.Security.Claims;
using App.Contracts.Account;
using App.Contracts.Authentication;
using App.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace App.Web.Controllers.Api;

[ApiController]
[Authorize]
[Route("api/account")]
public sealed class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AccountResponse>> Get()
    {
        var user = await GetCurrentUserAsync();
        return Ok(new AccountResponse(user.Email ?? string.Empty));
    }

    [HttpPut("password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var user = await GetCurrentUserAsync();
        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            var message = result.Errors.Any(error => error.Code == "PasswordMismatch")
                ? "Nuvarande lösenord stämmer inte."
                : string.Join(" ", result.Errors.Select(MapPasswordError));
            return BadRequest(new ApiErrorResponse(message));
        }

        await signInManager.RefreshSignInAsync(user);
        return NoContent();
    }

    private async Task<ApplicationUser> GetCurrentUserAsync()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Authenticated user is missing its identifier.");
        return await userManager.FindByIdAsync(id)
            ?? throw new InvalidOperationException("The authenticated user no longer exists.");
    }

    private static string MapPasswordError(IdentityError error) => error.Code switch
    {
        "PasswordTooShort" => "Lösenordet är för kort.",
        "PasswordRequiresDigit" => "Lösenordet måste innehålla minst en siffra.",
        "PasswordRequiresLower" => "Lösenordet måste innehålla minst en liten bokstav.",
        "PasswordRequiresUpper" => "Lösenordet måste innehålla minst en stor bokstav.",
        "PasswordRequiresNonAlphanumeric" => "Lösenordet måste innehålla minst ett specialtecken.",
        _ => "Lösenordet kunde inte uppdateras. Kontrollera lösenordskraven och försök igen."
    };
}
