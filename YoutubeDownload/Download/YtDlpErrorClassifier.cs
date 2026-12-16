using System.Text.RegularExpressions;
using YoutubeDownload.Results;

namespace YoutubeDownload.Download;

/// <summary>Maps yt-dlp's stderr text to a <see cref="FailureKind"/>. Message matching is brittle, so unknown text falls back to General.</summary>
public static partial class YtDlpErrorClassifier
{
    [GeneratedRegex(@"not a bot", RegexOptions.IgnoreCase)]
    private static partial Regex BotPattern();

    [GeneratedRegex(
        @"video unavailable|private video|this video is (not available|unavailable|private)|in your country|removed by the uploader|account associated with this video has been terminated|confirm your age|members-only|video has been removed",
        RegexOptions.IgnoreCase)]
    private static partial Regex UnavailablePattern();

    [GeneratedRegex(
        @"unable to download|timed out|timeout|temporary failure in name resolution|name or service not known|getaddrinfo failed|failed to resolve|connection (reset|refused|aborted)|network is unreachable|urlopen error|http error 5\d\d|remote end closed|ssl: ",
        RegexOptions.IgnoreCase)]
    private static partial Regex NetworkPattern();

    public static FailureKind Classify(IEnumerable<string> stderrLines)
    {
        var text = string.Join('\n', stderrLines);

        if (BotPattern().IsMatch(text)) return FailureKind.BotDetected;
        if (UnavailablePattern().IsMatch(text)) return FailureKind.VideoUnavailable;
        if (NetworkPattern().IsMatch(text)) return FailureKind.Network;
        return FailureKind.General;
    }
}
