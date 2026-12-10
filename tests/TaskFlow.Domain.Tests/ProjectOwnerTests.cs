using TaskFlow.Domain.Entities;

namespace TaskFlow.Domain.Tests;

public class ProjectOwnerTests
{
    [Fact]
    public void AssignOwner_ValidId_SetsOwnerId()
    {
        var project = new Project("Client A");

        project.AssignOwner("user-1");

        Assert.Equal("user-1", project.OwnerId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AssignOwner_EmptyId_ThrowsArgumentException(string? ownerId)
    {
        var project = new Project("Client A");

        Assert.Throws<ArgumentException>(() => project.AssignOwner(ownerId!));
        Assert.Null(project.OwnerId);
    }
}