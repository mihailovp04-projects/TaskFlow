using NSubstitute;
using TaskFlow.Domain.Abstractions;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Services;
using TaskFlow.Domain.Tests.Fakes;

namespace TaskFlow.Domain.Tests;

public class TaskServiceMockTests
{
    private static readonly DateTime Now = new(2026, 10, 24, 9, 0, 0, DateTimeKind.Utc);

    private readonly ITaskRepository _repository = Substitute.For<ITaskRepository>();
    private readonly TaskService _service;

    public TaskServiceMockTests()
    {
        _service = new TaskService(_repository, new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task GetAllAsync_Filter_PassesFilterToRepositoryAndReturnsResult()
    {
        var filter = new TaskFilter(TaskItemStatus.Todo, null, null, "write");
        IReadOnlyList<TaskItem> found =
        [
            CreateTask(1, "Write API", TaskItemStatus.Todo),
            CreateTask(3, "Write docs", TaskItemStatus.Todo)
        ];
        _repository.SearchAsync(filter, Arg.Any<CancellationToken>()).Returns(found);

        var result = await _service.GetAllAsync(filter);

        Assert.Same(found, result);
        await _repository.Received(1).SearchAsync(filter, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAllAsync_NullFilter_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _service.GetAllAsync(null!));
    }

    [Fact]
    public async Task CreateAsync_NewTask_SetsCreatedAtFromClockAndAddsToRepository()
    {
        var task = new TaskItem("Prepare demo", TaskPriority.High);

        var created = await _service.CreateAsync(task);

        Assert.Same(task, created);
        Assert.Equal(Now, created.CreatedAt);
        await _repository.Received(1).AddAsync(task, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_UnknownTask_ReturnsFalseAndDoesNotSave()
    {
        var updated = await _service.UpdateAsync(CreateTask(42, "Ghost", TaskItemStatus.Todo));

        Assert.False(updated);
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<TaskItem>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_ExistingTask_SavesAndReturnsTrue()
    {
        var task = CreateTask(1, "Write tests", TaskItemStatus.Todo);
        _repository.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(task);
        task.Title = "Write more tests";

        var updated = await _service.UpdateAsync(task);

        Assert.True(updated);
        await _repository.Received(1).UpdateAsync(task, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatusAsync_UnknownTask_ReturnsNullAndDoesNotSave()
    {
        var result = await _service.ChangeStatusAsync(42, TaskItemStatus.InProgress);

        Assert.Null(result);
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<TaskItem>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(TaskItemStatus.Todo, TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Todo, TaskItemStatus.Done)]
    [InlineData(TaskItemStatus.InProgress, TaskItemStatus.Done)]
    [InlineData(TaskItemStatus.Done, TaskItemStatus.Todo)]
    public async Task ChangeStatusAsync_ValidTransition_ChangesStatusAndSaves(TaskItemStatus from, TaskItemStatus to)
    {
        var task = CreateTask(1, "Write tests", from);
        _repository.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(task);

        var result = await _service.ChangeStatusAsync(1, to);

        Assert.Same(task, result);
        Assert.Equal(to, task.Status);
        await _repository.Received(1).UpdateAsync(task, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(TaskItemStatus.Todo, TaskItemStatus.Todo)]
    [InlineData(TaskItemStatus.Done, TaskItemStatus.InProgress)]
    public async Task ChangeStatusAsync_InvalidTransition_ThrowsAndDoesNotSave(TaskItemStatus from, TaskItemStatus to)
    {
        var task = CreateTask(1, "Write tests", from);
        _repository.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(task);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.ChangeStatusAsync(1, to));

        Assert.Equal(from, task.Status);
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<TaskItem>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatusAsync_InProgressToDone_SetsCompletedAtFromClock()
    {
        var task = CreateTask(1, "Write tests", TaskItemStatus.InProgress);
        _repository.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(task);

        await _service.ChangeStatusAsync(1, TaskItemStatus.Done);

        Assert.Equal(Now, task.CompletedAt);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DeleteAsync_RepositoryResult_IsReturnedAsIs(bool deletedInRepository)
    {
        _repository.DeleteAsync(7, Arg.Any<CancellationToken>()).Returns(deletedInRepository);

        var deleted = await _service.DeleteAsync(7);

        Assert.Equal(deletedInRepository, deleted);
        await _repository.Received(1).DeleteAsync(7, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetStatsAsync_Always_PassesCurrentTimeFromClock()
    {
        await _service.GetStatsAsync();

        await _repository.Received(1).GetStatsAsync(Now, Arg.Any<CancellationToken>());
    }

    private static TaskItem CreateTask(int id, string title, TaskItemStatus status)
    {
        var task = new TaskItem(title) { Id = id };
        if (status == TaskItemStatus.InProgress)
            task.Start();
        if (status == TaskItemStatus.Done)
            task.Complete(Now);
        return task;
    }
}