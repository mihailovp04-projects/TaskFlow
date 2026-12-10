using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Extensions;
using TaskFlow.Api.Mappings;
using TaskFlow.Infrastructure.Projects;
using TaskFlow.Infrastructure.Tasks;
using TaskFlow.Shared.Dtos;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Route("api/projects")]
[Authorize]
public sealed class ProjectsController(
    IUserProjectService projects,
    IUserTaskService tasks,
    TimeProvider timeProvider,
    ILogger<ProjectsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProjectDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProjectDto>>> GetAll(CancellationToken cancellationToken)
    {
        var list = await projects.GetAllAsync(User.GetUserId(), cancellationToken);
        return Ok(list.Select(p => p.ToDto()).ToList());
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<ProjectDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var project = await projects.GetByIdAsync(User.GetUserId(), id, cancellationToken);
        if (project is null)
            return ProjectNotFound(id);

        return project.ToDto();
    }

    [HttpPost]
    [ProducesResponseType<ProjectDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProjectDto>> Create(
        [FromBody] CreateProjectRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        try
        {
            var created = await projects.CreateAsync(userId, request.ToEntity(), cancellationToken);
            logger.LogInformation("Project {ProjectId} created", created.Id);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created.ToDto());
        }
        catch (InvalidOperationException ex)
        {
            return ProjectConflict(ex.Message);
        }
        catch (DbUpdateException)
        {
            return ProjectConflict($"A project named '{request.Name}' already exists.");
        }
    }

    [HttpGet("{id:int}/tasks")]
    [ProducesResponseType<PagedResult<TaskDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<TaskDto>>> GetTasks(
        int id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();

        if (!await projects.ExistsAsync(userId, id, cancellationToken))
            return ProjectNotFound(id);

        var query = new TaskQuery { ProjectId = id, Page = page, PageSize = pageSize };
        var result = await tasks.GetPageAsync(userId, query, cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        return result.Map(t => t.ToDto(now));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateProjectRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        try
        {
            var updated = await projects.UpdateAsync(userId, id, request.Name, request.Description, request.Color, cancellationToken);
            if (!updated)
                return ProjectNotFound(id);

            logger.LogInformation("Project {ProjectId} updated", id);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return ProjectConflict(ex.Message);
        }
        catch (DbUpdateException)
        {
            return ProjectConflict($"A project named '{request.Name}' already exists.");
        }
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        try
        {
            var deleted = await projects.DeleteAsync(userId, id, cancellationToken);
            if (!deleted)
                return ProjectNotFound(id);

            logger.LogInformation("Project {ProjectId} deleted", id);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Project has tasks",
                detail: ex.Message);
        }
    }

    private ObjectResult ProjectNotFound(int id) =>
        Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Project not found",
            detail: $"Project {id} does not exist.");

    private ObjectResult ProjectConflict(string detail) =>
        Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Project already exists",
            detail: detail);
}