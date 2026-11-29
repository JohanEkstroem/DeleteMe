using System.Security.Claims;
using App.Contracts.Todos;
using App.Application.Todos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.Web.Controllers.Api;

[ApiController]
[Authorize]
[Route("api/todos")]
public sealed class TodosController(TodoService todoService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TodoResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TodoResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var ownerId = GetOwnerId();
        var todos = await todoService.GetAllAsync(ownerId, cancellationToken);
        return Ok(todos.Select(ToResponse).ToArray());
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<TodoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TodoResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var todo = await todoService.GetByIdAsync(GetOwnerId(), id, cancellationToken);
            return Ok(ToResponse(todo));
        }
        catch (TodoNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ProducesResponseType<TodoResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TodoResponse>> Create(
        CreateTodoRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var todo = await todoService.CreateAsync(
                GetOwnerId(), request.Title, request.Description, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = todo.Id }, ToResponse(todo));
        }
        catch (ArgumentException exception)
        {
            return ValidationError(exception);
        }
    }

    [HttpPut("{id:guid}")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateTodoRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await todoService.UpdateAsync(
                GetOwnerId(), id, request.Title, request.Description, cancellationToken);
            return NoContent();
        }
        catch (TodoNotFoundException)
        {
            return NotFound();
        }
        catch (ArgumentException exception)
        {
            return ValidationError(exception);
        }
    }

    [HttpPatch("{id:guid}/completion")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetCompletion(
        Guid id,
        SetTodoCompletionRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await todoService.SetCompletedAsync(GetOwnerId(), id, request.IsCompleted, cancellationToken);
            return NoContent();
        }
        catch (TodoNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpDelete("{id:guid}")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await todoService.DeleteAsync(GetOwnerId(), id, cancellationToken);
            return NoContent();
        }
        catch (TodoNotFoundException)
        {
            return NotFound();
        }
    }

    private string GetOwnerId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Authenticated user is missing its identifier.");

    private static TodoResponse ToResponse(TodoItem todo) =>
        new(todo.Id, todo.Title, todo.Description, todo.IsCompleted);

    private BadRequestObjectResult ValidationError(ArgumentException exception)
    {
        var field = exception.ParamName ?? "request";
        return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]>
        {
            [field] = [exception.Message]
        }));
    }
}
