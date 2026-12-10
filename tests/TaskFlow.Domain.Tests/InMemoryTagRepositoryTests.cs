using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Repositories;

namespace TaskFlow.Domain.Tests;

public class InMemoryTagRepositoryTests
{
    private readonly InMemoryTagRepository _repository = new();

    [Fact]
    public async Task AddAsync_TwoTags_AssignsSequentialIds()
    {
        var first = new Tag("work");
        var second = new Tag("home");

        await _repository.AddAsync(first);
        await _repository.AddAsync(second);

        Assert.Equal(1, first.Id);
        Assert.Equal(2, second.Id);
    }

    [Fact]
    public async Task GetByNameAsync_DifferentCase_FindsExistingTag()
    {
        await _repository.AddAsync(new Tag("urgent"));

        var found = await _repository.GetByNameAsync("  Urgent ");

        Assert.NotNull(found);
        Assert.Equal("urgent", found.Name);
    }

    [Fact]
    public async Task GetByIdsAsync_SomeIdsUnknown_ReturnsOnlyExisting()
    {
        await _repository.AddAsync(new Tag("a"));
        await _repository.AddAsync(new Tag("b"));

        var tags = await _repository.GetByIdsAsync([2, 99]);

        Assert.Equal("b", Assert.Single(tags).Name);
    }

    [Fact]
    public async Task GetSummariesAsync_TagWithTasks_ReturnsCountsSortedByName()
    {
        var work = new Tag("work");
        work.Tasks.Add(new TaskItem("Report"));
        work.Tasks.Add(new TaskItem("Meeting"));
        await _repository.AddAsync(work);
        await _repository.AddAsync(new Tag("home"));

        var summaries = await _repository.GetSummariesAsync();

        Assert.Equal(["home", "work"], summaries.Select(s => s.Name));
        Assert.Equal(2, summaries[1].TaskCount);
    }

    [Fact]
    public async Task GetSummaryByIdAsync_ExistingAndUnknown_ReturnsSummaryOrNull()
    {
        await _repository.AddAsync(new Tag("work"));

        var existing = await _repository.GetSummaryByIdAsync(1);
        var unknown = await _repository.GetSummaryByIdAsync(42);

        Assert.Equal("work", existing!.Name);
        Assert.Null(unknown);
    }

    [Fact]
    public async Task GetAllAsync_CancelledToken_ThrowsOperationCanceled()
    {
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _repository.GetAllAsync(new CancellationToken(canceled: true)));
    }
}