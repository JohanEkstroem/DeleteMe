using App.Contracts.Authentication;
using App.Infrastructure.Identity;
using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace App.Web.Controllers.Api;

[ApiController]
[Route("api/authentication")]
public sealed class AuthenticationController(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<AuthenticationResponse>> GetState()
    {
        var user = User;
        if (user.Identity?.IsAuthenticated != true)
        {
            return Ok(new AuthenticationResponse(false, null, null, Array.Empty<string>()));
        }

        return Ok(new AuthenticationResponse(
            true,
            user.FindFirstValue(ClaimTypes.NameIdentifier),
            user.FindFirstValue(ClaimTypes.Email) ?? user.Identity.Name,
            user.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToArray()));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<AuthenticationResponse>> Login(LoginRequest request)
    {
        var result = await signInManager.PasswordSignInAsync(
            request.Email, request.Password, request.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            var user = await userManager.FindByEmailAsync(request.Email)
                ?? throw new InvalidOperationException("The authenticated user no longer exists.");
            return Ok(await CreateResponseAsync(user));
        }

        var message = result.IsLockedOut
            ? "Kontot är tillfälligt spärrat. Försök igen senare."
            : result.IsNotAllowed
                ? "Kontot är inte aktiverat för inloggning."
                : "E-postadress eller lösenord stämmer inte.";
        return Unauthorized(new ApiErrorResponse(message));
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<AuthenticationResponse>> Register(RegisterRequest request)
    {
        var user = new ApplicationUser { UserName = request.Email, Email = request.Email };
        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return BadRequest(new ApiErrorResponse(string.Join(" ", result.Errors.Select(MapIdentityError))));
        }

        await signInManager.SignInAsync(user, isPersistent: false);
        return Ok(await CreateResponseAsync(user));
    }

    [HttpPost("logout")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return NoContent();
    }

    private static string MapIdentityError(IdentityError error) => error.Code switch
    {
        "DuplicateEmail" or "DuplicateUserName" => "Det finns redan ett konto med den e-postadressen.",
        "InvalidEmail" => "Ange en giltig e-postadress.",
        "PasswordTooShort" => "Lösenordet måste innehålla minst 12 tecken.",
        "PasswordRequiresDigit" => "Lösenordet måste innehålla minst en siffra.",
        "PasswordRequiresLower" => "Lösenordet måste innehålla minst en liten bokstav.",
        "PasswordRequiresUpper" => "Lösenordet måste innehålla minst en stor bokstav.",
        "PasswordRequiresNonAlphanumeric" => "Lösenordet måste innehålla minst ett specialtecken.",
        _ => "Kontot kunde inte skapas. Kontrollera uppgifterna och försök igen."
    };

    private async Task<AuthenticationResponse> CreateResponseAsync(ApplicationUser user) =>
        new(true, user.Id, user.Email, (await userManager.GetRolesAsync(user)).ToArray());
}
