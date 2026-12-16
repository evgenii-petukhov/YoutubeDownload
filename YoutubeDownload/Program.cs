using YoutubeDownload.Cli;
using YoutubeDownload.Cookies;
using YoutubeDownload.Download;
using YoutubeDownload.Results;

try
{
    return await RunAsync(args);
}
catch (DownloadException ex)
{
    Console.Error.WriteLine($"Error ({ex.Kind}): {ex.Message}");
    return (int)ex.Kind;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error ({FailureKind.General}): {ex.Message}");
    return (int)FailureKind.General;
}

static async Task<int> RunAsync(string[] args)
{
    if (args.Length != 1 || !VideoUrlValidator.TryParse(args[0], out var url))
    {
        throw new DownloadException(FailureKind.InvalidInput, "Usage: YoutubeDownload <youtube-video-url>");
    }

    var cancellationToken = CancellationToken.None;

    var cookies = await new CookieProvider().GetCookiesAsync(url, cancellationToken);
    using var cookieFile = NetscapeCookieFile.Create(cookies);

    var runner = new YtDlpRunner(new ProcessLauncher());
    var savedPath = await runner.DownloadAsync(url, cookieFile.Path, cookies.UserAgent, Console.Error.WriteLine, cancellationToken);

    Console.WriteLine($"Saved: {savedPath}");
    return 0;
}
