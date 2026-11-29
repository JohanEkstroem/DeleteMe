namespace App.Contracts.Todos;

public sealed record TodoResponse(
    Guid Id,
    string Title,
    string? Description,
    bool IsCompleted);
