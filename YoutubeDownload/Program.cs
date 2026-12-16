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
    var url = VideoUrlValidator.Validate(args);

    var cancellationToken = CancellationToken.None;
    var runner = new YtDlpRunner(new ProcessLauncher());
    await runner.EnsureAvailableAsync(cancellationToken);

    var cookies = await new CookieProvider().GetCookiesAsync(url, cancellationToken);
    using var cookieFile = NetscapeCookieFile.Create(cookies);

    var savedPath = await runner.DownloadAsync(url, cookieFile.Path, cookies.UserAgent, Console.Error.WriteLine, cancellationToken);

    Console.WriteLine($"Saved: {savedPath}");
    return 0;
}
