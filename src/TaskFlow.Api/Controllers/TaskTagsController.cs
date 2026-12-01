using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Extensions;
using TaskFlow.Domain.Abstractions;
using TaskFlow.Infrastructure.Tasks;
using TaskFlow.Shared.Dtos;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Route("api/tasks/{id:int}/tags")]
[Authorize]
public sealed class TaskTagsController(
    ITaskTagService taskTagService,
    IUserTaskService tasks,
    ILogger<TaskTagsController> logger) : ControllerBase
{
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetTags(
        int id,
        [FromBody] SetTaskTagsRequest request,
        CancellationToken cancellationToken)
    {
        if (await tasks.GetByIdAsync(User.GetUserId(), id, cancellationToken) is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Task not found",
                detail: $"Task {id} does not exist.");
        }

        var result = await taskTagService.SetTagsAsync(id, request.TagIds, cancellationToken);

        if (!result.TaskFound)
            return NotFound();

        if (result.MissingTagIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Unknown tags",
                detail: $"Tags not found: {string.Join(", ", result.MissingTagIds)}.");
        }

        logger.LogInformation("Task {TaskId} tags updated", id);
        return NoContent();
    }
}