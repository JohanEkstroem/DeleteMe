namespace App.Contracts.Authentication;

public sealed record AuthenticationResponse(
    bool IsAuthenticated,
    string? UserId,
    string? Email,
    IReadOnlyList<string> Roles);
