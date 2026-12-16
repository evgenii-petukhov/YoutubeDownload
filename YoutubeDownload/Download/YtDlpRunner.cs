using System.ComponentModel;
using YoutubeDownload.Results;

namespace YoutubeDownload.Download;

public sealed class YtDlpRunner(IProcessLauncher launcher)
{
    public const string Executable = "yt-dlp";

    public static IReadOnlyList<string> BuildArguments(Uri url, string cookieFilePath, string userAgent) =>
    [
        "--cookies", cookieFilePath,
        "--user-agent", userAgent,
        "--no-playlist",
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
        var recentErrors = new Queue<string>();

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
            recentErrors.Enqueue(line);
            if (recentErrors.Count > 5)
            {
                recentErrors.Dequeue();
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
            throw new DownloadException(
                FailureKind.General,
                $"{Executable} exited with code {exitCode}. {string.Join(" ", recentErrors)}".Trim());
        }

        return savedPath
            ?? throw new DownloadException(FailureKind.General, $"{Executable} finished but did not report the saved file.");
    }
}
