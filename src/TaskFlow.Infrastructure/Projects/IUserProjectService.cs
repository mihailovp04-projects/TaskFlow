using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Projects;

public sealed record ProjectSummary(Project Project, int TaskCount);

public interface IUserProjectService
{
    Task<IReadOnlyList<ProjectSummary>> GetAllAsync(string ownerId, CancellationToken ct = default);

    Task<ProjectSummary?> GetByIdAsync(string ownerId, int id, CancellationToken ct = default);

    Task<Project> CreateAsync(string ownerId, Project project, CancellationToken ct = default);

    Task<bool> UpdateAsync(string ownerId, int id, string name, string? description, string? color, CancellationToken ct = default);

    Task<bool> DeleteAsync(string ownerId, int id, CancellationToken ct = default);

    Task<bool> ExistsAsync(string ownerId, int id, CancellationToken ct = default);
}