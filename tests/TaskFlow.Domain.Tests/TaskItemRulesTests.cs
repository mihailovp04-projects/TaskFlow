using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Tests;

public class TaskItemRulesTests
{
    private static readonly DateTime Now = new(2026, 10, 24, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Constructor_BlankTitle_ThrowsArgumentException(string? title)
    {
        Assert.Throws<ArgumentException>(() => new TaskItem(title!));
    }

    [Fact]
    public void Constructor_TitleLongerThanMax_ThrowsArgumentException()
    {
        var title = new string('a', TaskItem.TitleMaxLength + 1);

        Assert.Throws<ArgumentException>(() => new TaskItem(title));
    }

    [Fact]
    public void Constructor_TitleWithSurroundingSpaces_IsTrimmed()
    {
        var task = new TaskItem("  Buy milk  ");

        Assert.Equal("Buy milk", task.Title);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void IsOverdue_DueDateOffsetInDays_ReturnsExpected(int offsetDays, bool expected)
    {
        var task = new TaskItem("Pay bills", dueDate: Now.AddDays(offsetDays));

        Assert.Equal(expected, task.IsOverdue(Now));
    }

    [Fact]
    public void IsOverdue_CompletedTaskWithPastDueDate_ReturnsFalse()
    {
        var task = new TaskItem("Pay bills", dueDate: Now.AddDays(-3));
        task.Complete(Now);

        Assert.False(task.IsOverdue(Now));
    }

    [Theory]
    [InlineData(TaskItemStatus.Todo, TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Todo, TaskItemStatus.Done)]
    [InlineData(TaskItemStatus.InProgress, TaskItemStatus.Done)]
    [InlineData(TaskItemStatus.Done, TaskItemStatus.Todo)]
    public void ChangeStatus_ValidTransition_SetsNewStatus(TaskItemStatus from, TaskItemStatus to)
    {
        var task = CreateTask(from);

        task.ChangeStatus(to, Now);

        Assert.Equal(to, task.Status);
    }

    [Theory]
    [InlineData(TaskItemStatus.Todo, TaskItemStatus.Todo)]
    [InlineData(TaskItemStatus.InProgress, TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.InProgress, TaskItemStatus.Todo)]
    [InlineData(TaskItemStatus.Done, TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Done, TaskItemStatus.Done)]
    public void ChangeStatus_InvalidTransition_ThrowsAndKeepsStatus(TaskItemStatus from, TaskItemStatus to)
    {
        var task = CreateTask(from);

        Assert.Throws<InvalidOperationException>(() => task.ChangeStatus(to, Now));
        Assert.Equal(from, task.Status);
    }

    [Fact]
    public void ChangeStatus_DoneToTodo_ClearsCompletedAt()
    {
        var task = CreateTask(TaskItemStatus.Done);

        task.ChangeStatus(TaskItemStatus.Todo, Now);

        Assert.Null(task.CompletedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AssignOwner_BlankOwnerId_ThrowsArgumentException(string ownerId)
    {
        var task = new TaskItem("Write tests");

        Assert.Throws<ArgumentException>(() => task.AssignOwner(ownerId));
    }

    private static TaskItem CreateTask(TaskItemStatus status)
    {
        var task = new TaskItem("Write tests");
        if (status == TaskItemStatus.InProgress)
            task.Start();
        if (status == TaskItemStatus.Done)
            task.Complete(Now);
        return task;
    }
}