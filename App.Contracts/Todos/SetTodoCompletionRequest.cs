namespace App.Contracts.Todos;

public sealed class SetTodoCompletionRequest
{
    public bool IsCompleted { get; init; }
}
