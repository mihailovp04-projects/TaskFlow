using NSubstitute;
using TaskFlow.Domain.Abstractions;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Services;

namespace TaskFlow.Domain.Tests;

public class TaskTagServiceTests
{
    private readonly ITaskRepository _tasks = Substitute.For<ITaskRepository>();
    private readonly ITagRepository _tags = Substitute.For<ITagRepository>();
    private readonly TaskTagService _service;

    public TaskTagServiceTests()
    {
        _service = new TaskTagService(_tasks, _tags);
    }

    [Fact]
    public async Task SetTagsAsync_TaskNotFound_ReturnsTaskNotFoundAndDoesNotSave()
    {
        _tasks.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns((TaskItem?)null);

        var result = await _service.SetTagsAsync(1, [10]);

        Assert.False(result.TaskFound);
        await _tasks.DidNotReceive().UpdateAsync(Arg.Any<TaskItem>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetTagsAsync_UnknownTagIds_ReturnsMissingIdsSortedAndDoesNotSave()
    {
        var task = new TaskItem("Task") { Id = 1 };
        _tasks.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(task);
        _tags.GetByIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(new List<Tag> { NewTag(10, "work") });

        var result = await _service.SetTagsAsync(1, [10, 30, 20]);

        Assert.True(result.TaskFound);
        Assert.Equal([20, 30], result.MissingTagIds);
        await _tasks.DidNotReceive().UpdateAsync(Arg.Any<TaskItem>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetTagsAsync_ValidTags_ReplacesTaskTagsAndSavesOnce()
    {
        var task = new TaskItem("Task") { Id = 1 };
        var old = NewTag(1, "old");
        var keep = NewTag(2, "keep");
        var added = NewTag(3, "new");
        task.Tags.Add(old);
        task.Tags.Add(keep);
        _tasks.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(task);
        _tags.GetByIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(new List<Tag> { keep, added });

        var result = await _service.SetTagsAsync(1, [2, 3, 3]);

        Assert.Empty(result.MissingTagIds);
        Assert.Equal([2, 3], task.Tags.Select(t => t.Id).Order());
        await _tasks.Received(1).UpdateAsync(task, Arg.Any<CancellationToken>());
    }

    private static Tag NewTag(int id, string name) => new(name) { Id = id };
}