using System.Text.Json;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Domain.Reports;
using TaskFlow.Domain.Services;

namespace TaskFlow.Domain.Tests;

public class ReportAndExportTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void OverdueReport_TaskTwoDaysLate_ShowsDaysLateAndSkipsFutureTask()
    {
        var late = new TaskItem("Pay rent", TaskPriority.High, Now.AddDays(-2));
        var future = new TaskItem("Plan holiday", TaskPriority.Low, Now.AddDays(3));

        var text = new OverdueReport().Render([late, future], Now);

        Assert.Contains("Pay rent", text);
        Assert.Contains("просрочено на 2 дн.", text);
        Assert.DoesNotContain("Plan holiday", text);
    }

    [Fact]
    public void OverdueReport_LateTaskCompleted_ShowsNoData()
    {
        var late = new TaskItem("Pay rent", TaskPriority.High, Now.AddDays(-2));
        late.Complete(Now);

        var text = new OverdueReport().Render([late], Now);

        Assert.Contains("(нет данных)", text);
    }

    [Fact]
    public void ByPriorityReport_MixedTasks_GroupsByPriorityHighestFirst()
    {
        var highDone = new TaskItem("Deploy", TaskPriority.High);
        highDone.Complete(Now);
        var highOpen = new TaskItem("Fix bug", TaskPriority.High);
        var low = new TaskItem("Tidy desk", TaskPriority.Low);

        var text = new ByPriorityReport().Render([low, highDone, highOpen], Now);

        Assert.Contains("High: всего 2, выполнено 1", text);
        Assert.Contains("Low: всего 1, выполнено 0", text);
        Assert.True(text.IndexOf("High:", StringComparison.Ordinal) < text.IndexOf("Low:", StringComparison.Ordinal));
    }

    [Fact]
    public void TaskExporter_TwoTasks_WritesJsonRowsWithAllFields()
    {
        var withDate = new TaskItem("Write report", TaskPriority.High, new DateTime(2026, 12, 20)) { Id = 7 };
        var withoutDate = new TaskItem("Read book") { Id = 8 };

        var json = new TaskExporter().Export([withDate, withoutDate]);

        using var document = JsonDocument.Parse(json);
        var rows = document.RootElement;
        Assert.Equal(2, rows.GetArrayLength());
        Assert.Equal(7, rows[0].GetProperty("id").GetInt32());
        Assert.Equal("Write report", rows[0].GetProperty("title").GetString());
        Assert.Equal("High", rows[0].GetProperty("priority").GetString());
        Assert.Equal("Todo", rows[0].GetProperty("status").GetString());
        Assert.Equal("2026-12-20", rows[0].GetProperty("dueDate").GetString());
        Assert.Equal(JsonValueKind.Null, rows[1].GetProperty("dueDate").ValueKind);
    }

    [Fact]
    public void TaskExporter_NoTasks_ReturnsEmptyArray()
    {
        var json = new TaskExporter().Export([]);

        using var document = JsonDocument.Parse(json);
        Assert.Equal(0, document.RootElement.GetArrayLength());
    }
}