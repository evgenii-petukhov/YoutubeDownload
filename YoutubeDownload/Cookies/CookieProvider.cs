using Microsoft.Playwright;
using YoutubeDownload.Results;

namespace YoutubeDownload.Cookies;

/// <summary>Opens the video page in headless Firefox and collects the resulting cookies.</summary>
public sealed class CookieProvider
{
    private const float NavigationTimeoutMs = 30_000;
    private static readonly string[] CookieDomains = ["youtube.com", "google.com"];

    public async Task<CookieSet> GetCookiesAsync(Uri videoUrl, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            using var playwright = await Playwright.CreateAsync();
            await using var browser = await LaunchFirefoxAsync(playwright);

            // Closing the browser makes any in-flight Playwright call throw, which is how cancellation reaches it.
            using var cancelRegistration = cancellationToken.Register(() => _ = browser.CloseAsync());
            await using var context = await browser.NewContextAsync(new BrowserNewContextOptions { Locale = "en-US" });
            var page = await context.NewPageAsync();

            await page.GotoAsync(videoUrl.AbsoluteUri, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = NavigationTimeoutMs,
            });

            await DismissConsentAsync(page);
            await SettleAsync(page, cancellationToken);

            var userAgent = await page.EvaluateAsync<string>("navigator.userAgent");
            var cookies = (await context.CookiesAsync())
                .Where(c => CookieDomains.Any(d => c.Domain.EndsWith(d, StringComparison.OrdinalIgnoreCase)))
                .Select(c => new BrowserCookie(
                    c.Domain, c.Path, c.Name, c.Value, c.Secure, c.HttpOnly,
                    c.Expires > 0 ? (long)c.Expires : 0))
                .ToList();

            if (cookies.Count == 0)
            {
                throw new DownloadException(FailureKind.Browser, "The browser session did not return any YouTube cookies.");
            }

            return new CookieSet(cookies, userAgent);
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellationToken);
        }
        catch (TimeoutException ex)
        {
            throw new DownloadException(FailureKind.Network, "Timed out while loading YouTube in the browser.", ex);
        }
        catch (PlaywrightException ex)
        {
            var kind = IsNetworkError(ex.Message) ? FailureKind.Network : FailureKind.Browser;
            throw new DownloadException(kind, $"Browser session failed: {FirstLine(ex.Message)}", ex);
        }
    }

    /// <summary>True when a Playwright error message describes a network failure rather than a browser problem.</summary>
    public static bool IsNetworkError(string message) =>
        message.Contains("net::ERR_", StringComparison.Ordinal)
        || message.Contains("NS_ERROR_UNKNOWN_HOST", StringComparison.Ordinal)
        || message.Contains("NS_ERROR_NET_", StringComparison.Ordinal)
        || message.Contains("NS_ERROR_CONNECTION_REFUSED", StringComparison.Ordinal)
        || message.Contains("NS_ERROR_OFFLINE", StringComparison.Ordinal);

    private static async Task<IBrowser> LaunchFirefoxAsync(IPlaywright playwright)
    {
        try
        {
            return await playwright.Firefox.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        }
        catch (PlaywrightException ex)
        {
            throw new DownloadException(
                FailureKind.Browser,
                $"Could not launch headless Firefox: {FirstLine(ex.Message)} "
                + "If it is not installed, run 'pwsh playwright.ps1 install --with-deps firefox' from the app folder (as root on Linux).",
                ex);
        }
    }

    // YouTube may redirect to a consent page first. Best-effort: failing to find it is not an error.
    private static async Task DismissConsentAsync(IPage page)
    {
        try
        {
            var button = page.Locator("button:has-text('Reject all'), button:has-text('Accept all')").First;
            await button.ClickAsync(new LocatorClickOptions { Timeout = 3_000 });
            await page.WaitForURLAsync(u => u.Contains("youtube.com/watch"), new PageWaitForURLOptions { Timeout = 10_000 });
        }
        catch (TimeoutException)
        {
        }
    }

    private static async Task SettleAsync(IPage page, CancellationToken cancellationToken)
    {
        try
        {
            await page.WaitForLoadStateAsync(LoadState.Load, new PageWaitForLoadStateOptions { Timeout = 10_000 });
        }
        catch (TimeoutException)
        {
        }

        await Task.Delay(2_000, cancellationToken);
    }

    private static string FirstLine(string message) =>
        message.Split('\n', 2)[0].Trim();
}
