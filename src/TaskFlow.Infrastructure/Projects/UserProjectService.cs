using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Infrastructure.Data;

namespace TaskFlow.Infrastructure.Projects;

public sealed class UserProjectService(TaskFlowDbContext db, TimeProvider timeProvider) : IUserProjectService
{
    public async Task<IReadOnlyList<ProjectSummary>> GetAllAsync(string ownerId, CancellationToken ct = default) =>
        await db.Projects
            .AsNoTracking()
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .Select(p => new ProjectSummary(p, p.Tasks.Count(t => t.OwnerId == ownerId)))
            .ToListAsync(ct);

    public Task<ProjectSummary?> GetByIdAsync(string ownerId, int id, CancellationToken ct = default) =>
        db.Projects
            .AsNoTracking()
            .Where(p => p.Id == id && p.OwnerId == ownerId)
            .Select(p => new ProjectSummary(p, p.Tasks.Count(t => t.OwnerId == ownerId)))
            .FirstOrDefaultAsync(ct);

    public async Task<Project> CreateAsync(string ownerId, Project project, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(project);

        await EnsureNameIsFreeAsync(ownerId, project.Name, null, ct);

        project.AssignOwner(ownerId);
        project.CreatedAt = timeProvider.GetUtcNow().UtcDateTime;

        db.Projects.Add(project);
        await db.SaveChangesAsync(ct);
        return project;
    }

    public async Task<bool> UpdateAsync(string ownerId, int id, string name, string? description, string? color, CancellationToken ct = default)
    {
        var project = await FindOwnedAsync(ownerId, id, ct);
        if (project is null)
            return false;

        await EnsureNameIsFreeAsync(ownerId, name, id, ct);

        project.Name = name;
        project.Description = description;
        project.Color = color;

        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(string ownerId, int id, CancellationToken ct = default)
    {
        var project = await FindOwnedAsync(ownerId, id, ct);
        if (project is null)
            return false;

        if (await db.Tasks.AnyAsync(t => t.ProjectId == id, ct))
            throw new InvalidOperationException($"Project {id} contains tasks and cannot be deleted.");

        db.Projects.Remove(project);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public Task<bool> ExistsAsync(string ownerId, int id, CancellationToken ct = default) =>
        db.Projects.AnyAsync(p => p.Id == id && p.OwnerId == ownerId, ct);

    private Task<Project?> FindOwnedAsync(string ownerId, int id, CancellationToken ct) =>
        db.Projects.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId, ct);

    private async Task EnsureNameIsFreeAsync(string ownerId, string name, int? exceptId, CancellationToken ct)
    {
        var trimmed = name.Trim();
        var taken = await db.Projects.AnyAsync(
            p => p.OwnerId == ownerId && p.Name == trimmed && p.Id != exceptId, ct);

        if (taken)
            throw new InvalidOperationException($"A project named '{trimmed}' already exists.");
    }
}