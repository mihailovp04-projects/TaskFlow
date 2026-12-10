using TaskFlow.Domain.Notifications;
using TaskFlow.Domain.Tests.Fakes;

namespace TaskFlow.Domain.Tests;

public class NotifierTests
{
    [Fact]
    public void CompositeNotifier_TwoNotifiers_SendsMessageToEach()
    {
        var first = new RecordingNotifier();
        var second = new RecordingNotifier();
        var composite = new CompositeNotifier(first, second);

        composite.Notify("Task 1 created");

        Assert.Equal(["Task 1 created"], first.Messages);
        Assert.Equal(["Task 1 created"], second.Messages);
    }

    [Fact]
    public void CompositeNotifier_NoNotifiers_DoesNotThrow()
    {
        var composite = new CompositeNotifier();

        var exception = Record.Exception(() => composite.Notify("nothing"));

        Assert.Null(exception);
    }

    [Fact]
    public void FileNotifier_TwoMessages_AppendsTwoLines()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"taskflow-{Guid.NewGuid():N}");
        var file = Path.Combine(directory, "notifications.log");
        var notifier = new FileNotifier(file);

        try
        {
            notifier.Notify("first");
            notifier.Notify("second");

            var lines = File.ReadAllLines(file);
            Assert.Equal(2, lines.Length);
            Assert.EndsWith("first", lines[0]);
            Assert.EndsWith("second", lines[1]);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void FileNotifier_EmptyPath_ThrowsArgumentException(string? path)
    {
        Assert.Throws<ArgumentException>(() => new FileNotifier(path!));
    }

    [Fact]
    public void ConsoleNotifier_Notify_WritesMessageToConsole()
    {
        var original = Console.Out;
        using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            new ConsoleNotifier().Notify("hello");
        }
        finally
        {
            Console.SetOut(original);
        }

        Assert.Contains("hello", writer.ToString());
    }
}