using System.ComponentModel.DataAnnotations;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Shared.Dtos;

public sealed class CreateProjectRequest
{
    [Required]
    [StringLength(Project.NameMaxLength)]
    public string Name { get; set; } = string.Empty;

    [StringLength(Project.DescriptionMaxLength)]
    public string? Description { get; set; }

    [RegularExpression("^#[0-9A-Fa-f]{6}$")]
    public string? Color { get; set; }

}
