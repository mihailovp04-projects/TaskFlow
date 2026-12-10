using TaskFlow.Web.Models;

namespace TaskFlow.Web.Tests;

public class TaskFormModelTagsTests
{
    [Theory]
    [InlineData("urgent, client", new[] { "urgent", "client" })]
    [InlineData(" a ,, b ,", new[] { "a", "b" })]
    [InlineData("Urgent, urgent", new[] { "Urgent" })]
    [InlineData("", new string[0])]
    public void ParseTags_Text_ReturnsCleanDistinctNames(string text, string[] expected)
    {
        var tags = TaskFormModel.ParseTags(text);

        Assert.Equal(expected, tags);
    }
}