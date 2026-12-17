namespace YoutubeDownload.Results;

/// <summary>
/// Failure types reported by the app. The numeric value is the process exit code
/// (see specs/001-youtube-cookie-download/contracts/cli.md). 0 is reserved for success.
/// </summary>
public enum FailureKind
{
    General = 1,
    InvalidInput = 2,
    Browser = 3,
    DownloaderMissing = 4,
    VideoUnavailable = 5,
    BotDetected = 6,
    Network = 7,
}
