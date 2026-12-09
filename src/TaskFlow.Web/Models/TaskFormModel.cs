using System.ComponentModel.DataAnnotations;
using TaskFlow.Domain.Enums;
using TaskFlow.Shared.Dtos;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Web.Models;

public sealed class TaskFormModel : IValidatableObject
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(TaskItem.TitleMaxLength, ErrorMessage = "Title must be at most {1} characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(TaskItem.DescriptionMaxLength, ErrorMessage = "Description must be at most {1} characters.")]
    public string? Description { get; set; }

    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public DateTime? DueDate { get; set; }

    public int? ProjectId { get; set; }

    public static TaskFormModel FromDto(TaskDto dto) => new()
    {
        Title = dto.Title,
        Description = dto.Description,
        Priority = dto.Priority,
        DueDate = dto.DueDate,
        ProjectId = dto.ProjectId
    };

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var description = Description?.Trim() ?? string.Empty;

        if (Priority == TaskPriority.Critical && description.Length < 10)
        {
            yield return new ValidationResult(
                "Critical tasks need a description of at least 10 characters.",
                new[] { nameof(Description) });
        }
    }

    public CreateTaskRequest ToCreateRequest() => new()
    {
        Title = Title.Trim(),
        Description = NormalizeText(Description),
        Priority = Priority,
        DueDate = DueDate,
        ProjectId = ProjectId
    };

    public UpdateTaskRequest ToUpdateRequest() => new()
    {
        Title = Title.Trim(),
        Description = NormalizeText(Description),
        Priority = Priority,
        DueDate = DueDate,
        ProjectId = ProjectId
    };

    // пустое описание отправляем как null, а не как "   "
    private static string? NormalizeText(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
