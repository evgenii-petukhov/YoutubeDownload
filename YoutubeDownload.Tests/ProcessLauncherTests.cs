using System.Diagnostics;
using FluentAssertions;
using YoutubeDownload.Download;

namespace YoutubeDownload.Tests;

public class ProcessLauncherTests
{
    private static (string File, string[] Args) Sleep(int seconds) =>
        OperatingSystem.IsWindows()
            ? ("powershell", ["-NoProfile", "-Command", $"Start-Sleep -Seconds {seconds}"])
            : ("sleep", [seconds.ToString()]);

    [Test]
    public async Task RunAsync_ReturnsExitCodeAndStreamsOutput()
    {
        var (file, args) = OperatingSystem.IsWindows()
            ? ("cmd", new[] { "/c", "echo hello" })
            : ("echo", ["hello"]);
        var lines = new List<string>();

        var exit = await new ProcessLauncher().RunAsync(file, args, lines.Add, _ => { }, CancellationToken.None);

        exit.Should().Be(0);
        lines.Should().Contain("hello");
    }

    [Test]
    public async Task RunAsync_WhenCancelled_KillsChildAndThrows()
    {
        var (file, args) = Sleep(30);
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
        var watch = Stopwatch.StartNew();

        var act = () => new ProcessLauncher().RunAsync(file, args, _ => { }, _ => { }, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(15));
    }

    [Test]
    public async Task RunAsync_ExecutableMissing_ThrowsWin32Exception()
    {
        var act = () => new ProcessLauncher().RunAsync("definitely-not-a-real-binary-xyz", [], _ => { }, _ => { }, CancellationToken.None);

        await act.Should().ThrowAsync<System.ComponentModel.Win32Exception>();
    }
}
