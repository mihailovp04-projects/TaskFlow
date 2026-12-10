using TaskFlow.Domain.Entities;

namespace TaskFlow.Domain.Tests;

public class TaskItemTagsTests
{
    [Fact]
    public void ReplaceTags_NewSet_ReplacesOldTags()
    {
        var task = new TaskItem("Task");
        task.ReplaceTags([new Tag("old")]);

        task.ReplaceTags([new Tag("work"), new Tag("home")]);

        Assert.Equal(["work", "home"], task.Tags.Select(t => t.Name));
    }

    [Fact]
    public void ReplaceTags_SameNameDifferentCase_KeepsOne()
    {
        var task = new TaskItem("Task");

        task.ReplaceTags([new Tag("urgent"), new Tag("Urgent")]);

        Assert.Equal("urgent", Assert.Single(task.Tags).Name);
    }

    [Fact]
    public void ReplaceTags_ElevenTags_ThrowsAndKeepsOldTags()
    {
        var task = new TaskItem("Task");
        task.ReplaceTags([new Tag("old")]);
        var eleven = Enumerable.Range(1, 11).Select(i => new Tag($"tag{i}"));

        Assert.Throws<ArgumentException>(() => task.ReplaceTags(eleven));
        Assert.Equal("old", Assert.Single(task.Tags).Name);
    }
}