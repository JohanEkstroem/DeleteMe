using App.Application.Administration;
using App.Application.Todos;
using App.Contracts.Administration;
using App.Contracts.Authentication;
using App.Contracts.Todos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.Web.Controllers.Api;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin")]
public sealed class AdminController(AdminManagementService adminService) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<AdminDashboardResponse>> GetDashboard(CancellationToken cancellationToken)
    {
        var dashboard = await adminService.GetDashboardAsync(cancellationToken);
        return Ok(new AdminDashboardResponse(
            dashboard.UserCount,
            dashboard.TodoCount,
            dashboard.CompletedTodoCount,
            dashboard.Users.Select(user => new AdminUserResponse(
                user.Id, user.Email, user.IsLocked, user.IsAdmin, user.TodoCount, user.CompletedTodoCount)).ToArray(),
            dashboard.Todos.Select(todo => new AdminTodoResponse(
                todo.Id, todo.OwnerId, todo.OwnerEmail, todo.Title, todo.Description, todo.IsCompleted)).ToArray()));
    }

    [HttpPut("users/{id}/lock")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> SetUserDisabled(
        string id,
        SetUserDisabledRequest request,
        CancellationToken cancellationToken) =>
        RunAdminActionAsync(
            () => adminService.SetUserDisabledAsync(id, request.IsDisabled, cancellationToken));

    [HttpDelete("users/{id}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteUser(string id, CancellationToken cancellationToken) =>
        RunAdminActionAsync(() => adminService.DeleteUserAsync(id, cancellationToken));

    [HttpPut("todos/{id:guid}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> UpdateTodo(
        Guid id,
        UpdateTodoRequest request,
        CancellationToken cancellationToken) =>
        RunAdminActionAsync(() => adminService.UpdateTodoAsync(
            id, request.Title, request.Description, cancellationToken));

    [HttpPatch("todos/{id:guid}/completion")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> SetTodoCompletion(
        Guid id,
        SetTodoCompletionRequest request,
        CancellationToken cancellationToken) =>
        RunAdminActionAsync(() => adminService.SetTodoCompletedAsync(
            id, request.IsCompleted, cancellationToken));

    [HttpDelete("todos/{id:guid}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteTodo(Guid id, CancellationToken cancellationToken) =>
        RunAdminActionAsync(() => adminService.DeleteTodoAsync(id, cancellationToken));

    private async Task<IActionResult> RunAdminActionAsync(Func<Task> action)
    {
        try
        {
            await action();
            return NoContent();
        }
        catch (TodoNotFoundException)
        {
            return NotFound();
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ApiErrorResponse(exception.Message));
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ApiErrorResponse(exception.Message));
        }
    }
}
