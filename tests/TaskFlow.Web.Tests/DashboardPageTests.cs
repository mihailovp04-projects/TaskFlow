using Bunit;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using TaskFlow.Domain.Enums;
using TaskFlow.Shared.Dtos;
using TaskFlow.Web.Pages;
using TaskFlow.Web.Services;

namespace TaskFlow.Web.Tests;

public class DashboardPageTests : BunitContext
{
    private readonly ITaskApiClient _api = Substitute.For<ITaskApiClient>();

    public DashboardPageTests()
    {
        Services.AddSingleton(_api);
    }

    [Fact]
    public void Render_NoOverdueTasks_ShowsEmptyMessage()
    {
        _api.GetDashboardAsync(Arg.Any<CancellationToken>()).Returns(Dashboard(total: 0, []));

        var cut = Render<Dashboard>();

        cut.WaitForAssertion(() => Assert.Contains("No overdue tasks.", cut.Markup));
        Assert.Equal("0", cut.Find("[data-card=total]").TextContent);
    }

    [Fact]
    public void Render_WithCounts_ShowsNumbersOnCards()
    {
        _api.GetDashboardAsync(Arg.Any<CancellationToken>()).Returns(Dashboard(total: 7, []));

        var cut = Render<Dashboard>();

        cut.WaitForAssertion(() => Assert.Equal("7", cut.Find("[data-card=total]").TextContent));
        Assert.Equal("2", cut.Find("[data-card=Todo]").TextContent);
        Assert.Equal("1", cut.Find("[data-card=Critical]").TextContent);
    }

    [Fact]
    public void Render_WithOverdueTasks_ShowsLinksToTaskDetails()
    {
        var late = new TaskDto { Id = 42, Title = "Pay invoice", Priority = TaskPriority.High, DueDate = DateTime.UtcNow.AddDays(-3), IsOverdue = true };
        _api.GetDashboardAsync(Arg.Any<CancellationToken>()).Returns(Dashboard(total: 1, [late]));

        var cut = Render<Dashboard>();

        cut.WaitForAssertion(() => Assert.Equal("tasks/42", cut.Find("li a").GetAttribute("href")));
        Assert.Contains("Overdue since", cut.Markup);
        Assert.DoesNotContain("No overdue tasks.", cut.Markup);
    }

    private static DashboardDto Dashboard(int total, IReadOnlyList<TaskDto> overdue) => new()
    {
        Total = total,
        ByStatus = new Dictionary<string, int> { ["Todo"] = 2, ["InProgress"] = 0, ["Done"] = 0 },
        ByPriority = new Dictionary<string, int> { ["Low"] = 0, ["Medium"] = 0, ["High"] = 0, ["Critical"] = 1 },
        Overdue = overdue.Count,
        OverdueTasks = overdue
    };
}