using System.ComponentModel.DataAnnotations;
using TaskFlow.Domain.Entities;
using TaskFlow.Shared.Dtos;

namespace TaskFlow.Web.Models;

public sealed class ProjectFormModel
{
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(Project.NameMaxLength, ErrorMessage = "Name must be at most {1} characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(Project.DescriptionMaxLength, ErrorMessage = "Description must be at most {1} characters.")]
    public string? Description { get; set; }

    public CreateProjectRequest ToCreateRequest() => new()
    {
        Name = Name.Trim(),
        Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim()
    };
    public UpdateProjectRequest ToUpdateRequest(string? color) => new()
    {
        Name = Name.Trim(),
        Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
        Color = color
    };
}
