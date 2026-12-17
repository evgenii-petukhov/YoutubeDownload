using System.Runtime.InteropServices;
using YoutubeDownload.Cli;
using YoutubeDownload.Cookies;
using YoutubeDownload.Download;
using YoutubeDownload.Results;

using var cancellation = new CancellationTokenSource();

// Turn Ctrl+C (SIGINT) and `kill` (SIGTERM) into cancellation so the pipeline unwinds
// and its `using` blocks delete the cookie file instead of the process dying immediately.
void OnSignal(PosixSignalContext context)
{
    context.Cancel = true;
    cancellation.Cancel();
}

using var sigint = PosixSignalRegistration.Create(PosixSignal.SIGINT, OnSignal);
using var sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnSignal);

try
{
    return await RunAsync(args, cancellation.Token);
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine($"Error ({FailureKind.General}): Cancelled.");
    return (int)FailureKind.General;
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

static async Task<int> RunAsync(string[] args, CancellationToken cancellationToken)
{
    var url = VideoUrlValidator.Validate(args);

    var runner = new YtDlpRunner(new ProcessLauncher());
    await runner.EnsureAvailableAsync(cancellationToken);

    var cookies = await new CookieProvider().GetCookiesAsync(url, cancellationToken);
    using var cookieFile = NetscapeCookieFile.Create(cookies);

    var savedPath = await runner.DownloadAsync(url, cookieFile.Path, cookies.UserAgent, Console.Error.WriteLine, cancellationToken);

    Console.WriteLine($"Saved: {savedPath}");
    return 0;
}
