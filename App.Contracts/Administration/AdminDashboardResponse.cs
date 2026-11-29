namespace App.Contracts.Administration;

public sealed record AdminDashboardResponse(
    int UserCount,
    int TodoCount,
    int CompletedTodoCount,
    IReadOnlyList<AdminUserResponse> Users,
    IReadOnlyList<AdminTodoResponse> Todos);

public sealed record AdminUserResponse(
    string Id,
    string Email,
    bool IsLocked,
    bool IsAdmin,
    int TodoCount,
    int CompletedTodoCount);

public sealed record AdminTodoResponse(
    Guid Id,
    string? OwnerId,
    string OwnerEmail,
    string Title,
    string? Description,
    bool IsCompleted);

public sealed class SetUserDisabledRequest
{
    public bool IsDisabled { get; init; }
}
