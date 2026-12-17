using FluentAssertions;
using Moq;
using YoutubeDownload.Download;
using YoutubeDownload.Results;

namespace YoutubeDownload.Tests;

public class YtDlpRunnerTests
{
    private static readonly Uri Url = new("https://www.youtube.com/watch?v=dQw4w9WgXcQ");

    private static Mock<IProcessLauncher> Launcher(
        int exitCode,
        string[] stdout,
        string[] stderr,
        Action<IReadOnlyList<string>>? captureArgs = null)
    {
        var mock = new Mock<IProcessLauncher>();
        mock.Setup(l => l.RunAsync(
                It.IsAny<string>(),
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<Action<string>>(),
                It.IsAny<Action<string>>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, IReadOnlyList<string>, Action<string>, Action<string>, CancellationToken>(
                (_, args, onOut, onErr, _) =>
                {
                    captureArgs?.Invoke(args);
                    foreach (var line in stderr) onErr(line);
                    foreach (var line in stdout) onOut(line);
                })
            .ReturnsAsync(exitCode);
        return mock;
    }

    [Test]
    public async Task DownloadAsync_BuildsExpectedArguments()
    {
        IReadOnlyList<string>? captured = null;
        var launcher = Launcher(0, ["/out/video.mp4"], [], a => captured = a);

        await new YtDlpRunner(launcher.Object).DownloadAsync(Url, "/tmp/c.txt", "UA/1.0", _ => { }, CancellationToken.None);

        captured.Should().NotBeNull();
        var args = captured!;
        args.Should().ContainInOrder("--cookies", "/tmp/c.txt");
        args.Should().ContainInOrder("--user-agent", "UA/1.0");
        args.Should().Contain("--no-playlist");
        args.Should().ContainInOrder("--format-sort", "res:720");
        args.Should().Contain("--no-simulate");
        args.Should().ContainInOrder("--print", "after_move:filepath");
        args.Last().Should().Be(Url.AbsoluteUri);
        args.Count(a => a == Url.AbsoluteUri).Should().Be(1);
        launcher.Verify(l => l.RunAsync("yt-dlp", It.IsAny<IReadOnlyList<string>>(), It.IsAny<Action<string>>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task DownloadAsync_ReturnsLastPrintedPath()
    {
        var launcher = Launcher(0, ["", "/out/first.tmp", "/out/video.mp4", ""], []);

        var path = await new YtDlpRunner(launcher.Object).DownloadAsync(Url, "c", "UA", _ => { }, CancellationToken.None);

        path.Should().Be("/out/video.mp4");
    }

    [Test]
    public async Task DownloadAsync_ForwardsStderrToProgress()
    {
        var lines = new List<string>();
        var launcher = Launcher(0, ["/out/video.mp4"], ["[download] 50%", "[download] 100%"]);

        await new YtDlpRunner(launcher.Object).DownloadAsync(Url, "c", "UA", lines.Add, CancellationToken.None);

        lines.Should().Equal("[download] 50%", "[download] 100%");
    }

    [Test]
    public async Task DownloadAsync_NonZeroExit_Throws()
    {
        var launcher = Launcher(1, [], ["ERROR: something broke"]);

        var act = () => new YtDlpRunner(launcher.Object).DownloadAsync(Url, "c", "UA", _ => { }, CancellationToken.None);

        var ex = (await act.Should().ThrowAsync<DownloadException>()).Which;
        ex.Kind.Should().Be(FailureKind.General);
        ex.Message.Should().Contain("code 1").And.Contain("something broke");
    }

    [Test]
    public async Task DownloadAsync_NoPathPrinted_Throws()
    {
        var launcher = Launcher(0, [], []);

        var act = () => new YtDlpRunner(launcher.Object).DownloadAsync(Url, "c", "UA", _ => { }, CancellationToken.None);

        await act.Should().ThrowAsync<DownloadException>();
    }

    [Test]
    public async Task DownloadAsync_ExecutableMissing_ThrowsDownloaderMissing()
    {
        var launcher = new Mock<IProcessLauncher>();
        launcher.Setup(l => l.RunAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<Action<string>>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new System.ComponentModel.Win32Exception("not found"));

        var act = () => new YtDlpRunner(launcher.Object).DownloadAsync(Url, "c", "UA", _ => { }, CancellationToken.None);

        (await act.Should().ThrowAsync<DownloadException>()).Which.Kind.Should().Be(FailureKind.DownloaderMissing);
    }

    [TestCase("ERROR: [youtube] abc: Sign in to confirm you're not a bot", FailureKind.BotDetected)]
    [TestCase("ERROR: [youtube] abc: Video unavailable", FailureKind.VideoUnavailable)]
    [TestCase("ERROR: Unable to download webpage: Temporary failure in name resolution", FailureKind.Network)]
    [TestCase("ERROR: unexpected", FailureKind.General)]
    public async Task DownloadAsync_NonZeroExit_UsesClassifiedKind(string errorLine, FailureKind expected)
    {
        var launcher = Launcher(1, [], ["[download] 10%", errorLine]);

        var act = () => new YtDlpRunner(launcher.Object).DownloadAsync(Url, "c", "UA", _ => { }, CancellationToken.None);

        var ex = (await act.Should().ThrowAsync<DownloadException>()).Which;
        ex.Kind.Should().Be(expected);
        ex.Message.Should().Contain(errorLine);
    }

    [Test]
    public async Task EnsureAvailableAsync_Succeeds_WhenVersionCommandExitsZero()
    {
        var launcher = Launcher(0, [], []);

        await new YtDlpRunner(launcher.Object).EnsureAvailableAsync(CancellationToken.None);

        launcher.Verify(l => l.RunAsync("yt-dlp", It.Is<IReadOnlyList<string>>(a => a.SequenceEqual(new[] { "--version" })), It.IsAny<Action<string>>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task EnsureAvailableAsync_ExecutableMissing_ThrowsDownloaderMissing()
    {
        var launcher = new Mock<IProcessLauncher>();
        launcher.Setup(l => l.RunAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<Action<string>>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new System.ComponentModel.Win32Exception("not found"));

        var act = () => new YtDlpRunner(launcher.Object).EnsureAvailableAsync(CancellationToken.None);

        (await act.Should().ThrowAsync<DownloadException>()).Which.Kind.Should().Be(FailureKind.DownloaderMissing);
    }

    [Test]
    public async Task EnsureAvailableAsync_NonZeroExit_ThrowsDownloaderMissing()
    {
        var launcher = Launcher(2, [], []);

        var act = () => new YtDlpRunner(launcher.Object).EnsureAvailableAsync(CancellationToken.None);

        (await act.Should().ThrowAsync<DownloadException>()).Which.Kind.Should().Be(FailureKind.DownloaderMissing);
    }
}
