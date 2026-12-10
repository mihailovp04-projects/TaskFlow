using System.Text.Json.Serialization;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Entities;

public class TaskItem : BaseEntity
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2000;

    public const int MaxTags = 10;

    private string _title = string.Empty;
    private string? _description;

    // Идентификатор пользователя-владельца (AspNetUsers.Id). Домен не знает о классе AppUser
    public string? OwnerId { get; private set; }

    public void AssignOwner(string ownerId)
    {
        if (string.IsNullOrWhiteSpace(ownerId))
        {
            throw new ArgumentException("Owner id is required.", nameof(ownerId));
        }

        OwnerId = ownerId;
    }


    [JsonConstructor]
    private TaskItem()
    {
    }

    public TaskItem(string title, TaskPriority priority = TaskPriority.Medium, DateTime? dueDate = null, string? description = null)
    {
        Title = title;
        Priority = priority;
        DueDate = dueDate;
        Description = description;
    }

    public string Title
    {
        get => _title;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Название задачи обязательно.", nameof(Title));
            }

            string trimmed = value.Trim();
            if (trimmed.Length > TitleMaxLength)
            {
                throw new ArgumentException($"Название не может быть длиннее {TitleMaxLength} символов.", nameof(Title));
            }

            _title = trimmed;
        }
    }

    public string? Description
    {
        get => _description;
        set
        {
            if (value is not null && value.Length > DescriptionMaxLength)
            {
                throw new ArgumentException($"Описание не может быть длиннее {DescriptionMaxLength} символов.", nameof(Description));
            }

            _description = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }

    public TaskPriority Priority { get; set; }

    [JsonInclude]
    public TaskItemStatus Status { get; private set; } = TaskItemStatus.Todo;

    public DateTime? DueDate { get; set; }

    [JsonInclude]
    public DateTime? CompletedAt { get; private set; }

    public int? ProjectId { get; set; }

    [JsonIgnore]
    public Project? Project { get; set; }

    [JsonIgnore]
    public List<Tag> Tags { get; } = new();


    public void Start()
    {
        if (Status != TaskItemStatus.Todo)
        {
            throw new InvalidOperationException($"Начать можно только задачу в статусе {TaskItemStatus.Todo}, текущий статус: {Status}.");
        }

        Status = TaskItemStatus.InProgress;
    }

    public void Complete(DateTime now)
    {
        if (Status == TaskItemStatus.Done)
        {
            throw new InvalidOperationException("Задача уже выполнена.");
        }

        Status = TaskItemStatus.Done;
        CompletedAt = now;
    }

    public void Reopen()
    {
        if (Status != TaskItemStatus.Done)
        {
            throw new InvalidOperationException("Вернуть в работу можно только выполненную задачу.");
        }

        Status = TaskItemStatus.Todo;
        CompletedAt = null;
    }

    public void ReplaceTags(IEnumerable<Tag> tags)
    {
        ArgumentNullException.ThrowIfNull(tags);

        var unique = tags.DistinctBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToList();
        if (unique.Count > MaxTags)
        {
            throw new ArgumentException($"A task can have at most {MaxTags} tags.", nameof(tags));
        }

        Tags.Clear();
        Tags.AddRange(unique);
    }   

    public void ChangeStatus(TaskItemStatus newStatus, DateTime now)
    {
        switch (newStatus)
        {
            case TaskItemStatus.InProgress:
                Start();
                break;
            case TaskItemStatus.Done:
                Complete(now);
                break;
            case TaskItemStatus.Todo:
                Reopen();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(newStatus), newStatus, "Unknown task status.");
        }
    }

    public bool IsOverdue(DateTime now) =>
        Status != TaskItemStatus.Done
        && DueDate is not null
        && DueDate.Value.Date < now.Date;

    public override string ToString() =>
        $"#{Id} {Title} [{Priority}, {Status}]" + (DueDate is null ? string.Empty : $" срок: {DueDate:yyyy-MM-dd}");
}

