using Bunit;
using TaskFlow.Domain.Enums;
using TaskFlow.Web.Components;

namespace TaskFlow.Web.Tests;

public class PriorityBadgeTests : BunitContext
{
    [Theory]
    [InlineData(TaskPriority.Low, "priority-low")]
    [InlineData(TaskPriority.Medium, "priority-medium")]
    [InlineData(TaskPriority.High, "priority-high")]
    [InlineData(TaskPriority.Critical, "priority-critical")]
    public void Render_GivenPriority_ShowsNameAndCssClass(TaskPriority priority, string expectedCssClass)
    {
        var cut = Render<PriorityBadge>(p => p.Add(c => c.Priority, priority));

        var badge = cut.Find("span");
        Assert.Contains(expectedCssClass, badge.ClassList);
        Assert.Equal(priority.ToString(), badge.TextContent.Trim());
    }
}