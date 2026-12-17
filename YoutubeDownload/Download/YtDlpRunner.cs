using System.ComponentModel;
using YoutubeDownload.Results;

namespace YoutubeDownload.Download;

public sealed class YtDlpRunner(IProcessLauncher launcher)
{
    public const string Executable = "yt-dlp";

    private const int MaxStoredLines = 200;

    private static string Describe(FailureKind kind) => kind switch
    {
        FailureKind.BotDetected => "YouTube still treats the download as a bot even with browser cookies",
        FailureKind.VideoUnavailable => "The video is unavailable (private, removed, age- or region-restricted)",
        FailureKind.Network => "A network error interrupted the download",
        _ => "The download failed",
    };

    /// <summary>Checks that yt-dlp can be started, so the caller can fail before doing any browser work.</summary>
    public async Task EnsureAvailableAsync(CancellationToken cancellationToken)
    {
        int exitCode;
        try
        {
            exitCode = await launcher.RunAsync(Executable, ["--version"], _ => { }, _ => { }, cancellationToken);
        }
        catch (Win32Exception ex)
        {
            throw new DownloadException(FailureKind.DownloaderMissing, $"Could not start '{Executable}'. Is it installed and on PATH?", ex);
        }

        if (exitCode != 0)
        {
            throw new DownloadException(FailureKind.DownloaderMissing, $"'{Executable} --version' failed with exit code {exitCode}. Is the installation broken?");
        }
    }

    public static IReadOnlyList<string> BuildArguments(Uri url, string cookieFilePath, string userAgent) =>
    [
        "--cookies", cookieFilePath,
        "--user-agent", userAgent,
        "--no-playlist",
        "--format-sort", "res:720",
        "--no-simulate",
        "--print", "after_move:filepath",
        "--progress",
        "--newline",
        url.AbsoluteUri,
    ];

    /// <summary>Downloads the video and returns the saved file path.</summary>
    /// <param name="onProgress">Receives yt-dlp's progress and diagnostic lines.</param>
    public async Task<string> DownloadAsync(
        Uri url,
        string cookieFilePath,
        string userAgent,
        Action<string> onProgress,
        CancellationToken cancellationToken)
    {
        string? savedPath = null;
        var recentLines = new Queue<string>();

        void OnOutput(string line)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                savedPath = line.Trim();
            }
        }

        void OnError(string line)
        {
            onProgress(line);
            recentLines.Enqueue(line);
            if (recentLines.Count > MaxStoredLines)
            {
                recentLines.Dequeue();
            }
        }

        int exitCode;
        try
        {
            exitCode = await launcher.RunAsync(
                Executable,
                BuildArguments(url, cookieFilePath, userAgent),
                OnOutput,
                OnError,
                cancellationToken);
        }
        catch (Win32Exception ex)
        {
            throw new DownloadException(FailureKind.DownloaderMissing, $"Could not start '{Executable}'. Is it installed and on PATH?", ex);
        }

        if (exitCode != 0)
        {
            var kind = YtDlpErrorClassifier.Classify(recentLines);
            var detail = string.Join(" ", recentLines.Where(l => l.StartsWith("ERROR", StringComparison.Ordinal)).TakeLast(3));
            if (detail.Length == 0)
            {
                detail = string.Join(" ", recentLines.TakeLast(3));
            }

            throw new DownloadException(kind, $"{Describe(kind)} ({Executable} exit code {exitCode}). {detail}".Trim());
        }

        return savedPath
            ?? throw new DownloadException(FailureKind.General, $"{Executable} finished but did not report the saved file.");
    }
}
