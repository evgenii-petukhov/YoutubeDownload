namespace YoutubeDownload.Download;

/// <summary>Starts an external process and streams its output; a seam so tests can fake yt-dlp.</summary>
public interface IProcessLauncher
{
    /// <summary>Runs the process to completion and returns its exit code.</summary>
    Task<int> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        Action<string> onOutputLine,
        Action<string> onErrorLine,
        CancellationToken cancellationToken);
}
