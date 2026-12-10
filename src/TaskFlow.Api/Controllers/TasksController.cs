using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Extensions;
using TaskFlow.Api.Mappings;
using TaskFlow.Infrastructure.Tasks;
using TaskFlow.Shared.Dtos;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Route("api/tasks")]
[Authorize]
public sealed class TasksController(
    IUserTaskService tasks,
    TimeProvider timeProvider,
    ILogger<TasksController> logger) : ControllerBase
{
    // GET /api/tasks?status=&priority=&projectId=&search=&page=1&pageSize=20
    [HttpGet]
    public async Task<ActionResult<PagedResult<TaskDto>>> GetAll(
        [FromQuery] TaskQuery query,
        CancellationToken cancellationToken)
    {
        var page = await tasks.GetPageAsync(User.GetUserId(), query, cancellationToken);
        var now = Now();
        return page.Map(t => t.ToDto(now));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TaskDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var task = await tasks.GetByIdAsync(User.GetUserId(), id, cancellationToken);
        if (task is null)
            return TaskNotFound(id);

        return task.ToDto(Now());
    }

    [HttpPost]
    public async Task<ActionResult<TaskDto>> Create(
        [FromBody] CreateTaskRequest request,
        CancellationToken cancellationToken)
    {
        // Правило только на сервере: клиент его не знает, ошибка придёт под поле DueDate
        if (request.DueDate is { } dueDate && dueDate.Date < Now().Date)
            ModelState.AddModelError(nameof(CreateTaskRequest.DueDate), "Due date cannot be in the past.");

        await ValidateProjectAsync(request.ProjectId, cancellationToken);
        ValidateTagNames(request.Tags);

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var entity = request.ToEntity();
        if (request.Tags is not null)
            await tasks.AssignTagsAsync(entity, request.Tags, cancellationToken);

        var created = await tasks.CreateAsync(User.GetUserId(), entity, cancellationToken);
        logger.LogInformation("Task {TaskId} created with priority {Priority}", created.Id, created.Priority);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created.ToDto(Now()));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateProjectAsync(request.ProjectId, cancellationToken);
        ValidateTagNames(request.Tags);

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var task = await tasks.GetByIdAsync(User.GetUserId(), id, cancellationToken);
        if (task is null)
            return TaskNotFound(id);

        request.ApplyTo(task);
        if (request.Tags is not null)
            await tasks.AssignTagsAsync(task, request.Tags, cancellationToken);
        await tasks.UpdateAsync(task, cancellationToken);
        logger.LogInformation("Task {TaskId} updated", id);

        return NoContent();
    }

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> ChangeStatus(
        int id,
        [FromBody] ChangeStatusRequest request,
        CancellationToken cancellationToken)
    {
        // [Required] уже гарантировал, что Status не null
        var newStatus = request.Status!.Value;

        // Вне try: InvalidOperationException из GetUserId не должна превратиться в 409
        var userId = User.GetUserId();

        try
        {
            var task = await tasks.ChangeStatusAsync(userId, id, newStatus, cancellationToken);
            if (task is null)
                return TaskNotFound(id);

            logger.LogInformation("Task {TaskId} moved to status {Status}", id, task.Status);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning("Invalid status transition for task {TaskId} to {Status}: {Reason}",
                id, newStatus, ex.Message);
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Invalid status transition",
                detail: ex.Message);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await tasks.DeleteAsync(User.GetUserId(), id, cancellationToken);
        if (!deleted)
            return TaskNotFound(id);

        logger.LogInformation("Task {TaskId} deleted", id);
        return NoContent();
    }

    // Чужая и несуществующая задача выглядят одинаково: 404, а не 403
    private ObjectResult TaskNotFound(int id) =>
        Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Task not found",
            detail: $"Task {id} does not exist.");

    private async Task ValidateProjectAsync(int? projectId, CancellationToken cancellationToken)
    {
        if (projectId is { } id && !await tasks.ProjectExistsAsync(User.GetUserId(), id, cancellationToken))
            ModelState.AddModelError(nameof(CreateTaskRequest.ProjectId), $"Project {id} does not exist.");
    }
    private void ValidateTagNames(IReadOnlyCollection<string>? names)
    {
        if (names is not null && names.Any(n => n is not null && n.Trim().Length > Tag.NameMaxLength))
            ModelState.AddModelError(nameof(CreateTaskRequest.Tags), $"Tag name must be at most {Tag.NameMaxLength} characters.");
    }

    private DateTime Now() => timeProvider.GetUtcNow().UtcDateTime;
}
