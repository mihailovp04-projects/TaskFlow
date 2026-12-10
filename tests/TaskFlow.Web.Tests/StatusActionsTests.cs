using Bunit;
using TaskFlow.Domain.Enums;
using TaskFlow.Web.Components;

namespace TaskFlow.Web.Tests;

public class StatusActionsTests : BunitContext
{
    [Theory]
    [InlineData(TaskItemStatus.Todo, "Start,Complete")]
    [InlineData(TaskItemStatus.InProgress, "Complete")]
    [InlineData(TaskItemStatus.Done, "Reopen")]
    public void Render_Status_ShowsOnlyAllowedButtons(TaskItemStatus status, string expected)
    {
        var cut = Render<StatusActions>(p => p.Add(c => c.Status, status));

        var labels = cut.FindAll("button").Select(b => b.TextContent.Trim());

        Assert.Equal(expected.Split(','), labels);
    }

    [Fact]
    public void ClickStart_TodoTask_RaisesInProgress()
    {
        TaskItemStatus? raised = null;
        var cut = Render<StatusActions>(p => p
            .Add(c => c.Status, TaskItemStatus.Todo)
            .Add(c => c.OnAction, (TaskItemStatus? s) => raised = s));

        cut.Find("button").Click();

        Assert.Equal(TaskItemStatus.InProgress, raised);
    }

    [Fact]
    public void Render_Disabled_AllButtonsDisabled()
    {
        var cut = Render<StatusActions>(p => p
            .Add(c => c.Status, TaskItemStatus.Todo)
            .Add(c => c.Disabled, true));

        Assert.All(cut.FindAll("button"), b => Assert.True(b.HasAttribute("disabled")));
    }
}