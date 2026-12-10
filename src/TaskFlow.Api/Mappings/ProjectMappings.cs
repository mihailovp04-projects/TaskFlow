using TaskFlow.Domain.Entities;
using TaskFlow.Infrastructure.Projects;
using TaskFlow.Shared.Dtos;

namespace TaskFlow.Api.Mappings;

public static class ProjectMappings
{
    public static ProjectDto ToDto(this Project project, int taskCount = 0) => new()
    {
        Id = project.Id,
        Name = project.Name,
        Description = project.Description,
        CreatedAt = project.CreatedAt,
        Color = project.Color,
        TaskCount = taskCount
    };

    public static ProjectDto ToDto(this ProjectSummary summary) =>
        summary.Project.ToDto(summary.TaskCount);

    public static Project ToEntity(this CreateProjectRequest request) =>
        new(request.Name, request.Description)
        {
            Color = request.Color
        };
}