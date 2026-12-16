namespace YoutubeDownload.Results;

public sealed class DownloadException : Exception
{
    public FailureKind Kind { get; }

    public DownloadException(FailureKind kind, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Kind = kind;
    }
}
