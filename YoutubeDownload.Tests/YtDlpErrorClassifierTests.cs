using FluentAssertions;
using YoutubeDownload.Download;
using YoutubeDownload.Results;

namespace YoutubeDownload.Tests;

public class YtDlpErrorClassifierTests
{
    [TestCase("ERROR: [youtube] abc: Sign in to confirm you’re not a bot. Use --cookies-from-browser or --cookies for the authentication.", FailureKind.BotDetected)]
    [TestCase("ERROR: [youtube] abc: Sign in to confirm you're not a bot", FailureKind.BotDetected)]
    [TestCase("ERROR: [youtube] abc: Video unavailable", FailureKind.VideoUnavailable)]
    [TestCase("ERROR: [youtube] abc: Private video. Sign in if you've been granted access to this video", FailureKind.VideoUnavailable)]
    [TestCase("ERROR: [youtube] abc: The uploader has not made this video available in your country", FailureKind.VideoUnavailable)]
    [TestCase("ERROR: [youtube] abc: This video has been removed by the uploader", FailureKind.VideoUnavailable)]
    [TestCase("ERROR: [youtube] abc: Sign in to confirm your age", FailureKind.VideoUnavailable)]
    [TestCase("ERROR: Unable to download webpage: <urlopen error [Errno -3] Temporary failure in name resolution>", FailureKind.Network)]
    [TestCase("ERROR: unable to download video data: HTTP Error 503: Service Unavailable", FailureKind.Network)]
    [TestCase("ERROR: Read timed out.", FailureKind.Network)]
    [TestCase("ERROR: something nobody has seen before", FailureKind.General)]
    public void Classify_MapsMessageToKind(string line, FailureKind expected)
    {
        YtDlpErrorClassifier.Classify([line]).Should().Be(expected);
    }

    [Test]
    public void Classify_EmptyOutput_IsGeneral()
    {
        YtDlpErrorClassifier.Classify([]).Should().Be(FailureKind.General);
    }

    [Test]
    public void Classify_BotMessageWinsOverNetworkWording()
    {
        YtDlpErrorClassifier.Classify([
            "ERROR: Unable to download webpage",
            "ERROR: Sign in to confirm you're not a bot",
        ]).Should().Be(FailureKind.BotDetected);
    }

    [Test]
    public void Classify_IgnoresProgressLines()
    {
        YtDlpErrorClassifier.Classify(["[download]  50.0% of 10.00MiB at 1.00MiB/s ETA 00:05"]).Should().Be(FailureKind.General);
    }
}
