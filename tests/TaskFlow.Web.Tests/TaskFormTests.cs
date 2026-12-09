using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Web.Components;
using TaskFlow.Web.Models;
using TaskFlow.Web.Services;

namespace TaskFlow.Web.Tests;

public class TaskFormTests : BunitContext
{
    public TaskFormTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddScoped<BrowserDialogService>();
        Services.AddSingleton(new ToastService(JSInterop.JSRuntime));
    }

    [Fact]
    public void Submit_EmptyTitle_ShowsValidationMessageAndDoesNotCallOnSubmit()
    {
        var submitted = false;
        var cut = Render<TaskForm>(p => p
            .Add(c => c.Model, new TaskFormModel())
            .Add(c => c.OnSubmit, (TaskFormModel _) => submitted = true));

        cut.Find("form").Submit();

        Assert.False(submitted);
        Assert.NotEmpty(cut.FindAll(".validation-message"));
    }

    [Fact]
    public void Submit_TitleLongerThanMax_ShowsValidationMessage()
    {
        var submitted = false;
        var cut = Render<TaskForm>(p => p
            .Add(c => c.Model, new TaskFormModel())
            .Add(c => c.OnSubmit, (TaskFormModel _) => submitted = true));

        cut.Find("#title").Change(new string('a', TaskItem.TitleMaxLength + 1));
        cut.Find("form").Submit();

        Assert.False(submitted);
        Assert.NotEmpty(cut.FindAll(".validation-message"));
    }

    [Fact]
    public void Submit_ValidData_CallsOnSubmitWithEnteredValues()
    {
        TaskFormModel? submitted = null;
        var cut = Render<TaskForm>(p => p
            .Add(c => c.Model, new TaskFormModel())
            .Add(c => c.OnSubmit, (TaskFormModel model) => submitted = model));

        cut.Find("#title").Change("Write README");
        cut.Find("#priority").Change(TaskPriority.High.ToString());
        cut.Find("form").Submit();

        Assert.NotNull(submitted);
        Assert.Equal("Write README", submitted!.Title);
        Assert.Equal(TaskPriority.High, submitted.Priority);
        Assert.Empty(cut.FindAll(".validation-message"));
    }

    [Fact]
    public void Render_ServerErrorForDueDate_ShowsMessage()
    {
        IReadOnlyDictionary<string, string[]> errors = new Dictionary<string, string[]>
        {
            ["dueDate"] = ["Due date cannot be in the past."]
        };

        var cut = Render<TaskForm>(p => p
            .Add(c => c.Model, new TaskFormModel { Title = "Write README" })
            .Add(c => c.OnSubmit, (TaskFormModel _) => { })
            .Add(c => c.ServerErrors, errors));

        Assert.Contains(cut.FindAll(".validation-message"),
            message => message.TextContent.Contains("Due date cannot be in the past."));
    }
}