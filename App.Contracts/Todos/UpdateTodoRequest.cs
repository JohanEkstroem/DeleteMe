using System.ComponentModel.DataAnnotations;

namespace App.Contracts.Todos;

public sealed class UpdateTodoRequest
{
    [Required]
    public string Title { get; init; } = string.Empty;

    public string? Description { get; init; }
}
