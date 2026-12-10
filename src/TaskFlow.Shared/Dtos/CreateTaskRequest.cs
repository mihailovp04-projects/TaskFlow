using System.ComponentModel.DataAnnotations;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Shared.Dtos;

public sealed class CreateTaskRequest
{
    [Required]
    [StringLength(TaskItem.TitleMaxLength)]
    public string Title { get; set; } = string.Empty;

    [StringLength(TaskItem.DescriptionMaxLength)]
    public string? Description { get; set; }

    [EnumDataType(typeof(TaskPriority))]
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public DateTime? DueDate { get; set; }

    [Range(1, int.MaxValue)]
    public int? ProjectId { get; set; }

    [MaxLength(TaskItem.MaxTags, ErrorMessage = "A task can have at most {1} tags.")]
    public List<string>? Tags { get; set; }
}
