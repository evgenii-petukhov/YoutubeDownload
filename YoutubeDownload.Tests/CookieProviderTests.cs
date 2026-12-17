using FluentAssertions;
using YoutubeDownload.Cookies;

namespace YoutubeDownload.Tests;

public class CookieProviderTests
{
    [TestCase("net::ERR_NAME_NOT_RESOLVED at https://www.youtube.com/", true)]
    [TestCase("NS_ERROR_UNKNOWN_HOST", true)]
    [TestCase("NS_ERROR_NET_TIMEOUT", true)]
    [TestCase("NS_ERROR_CONNECTION_REFUSED", true)]
    [TestCase("Executable doesn't exist at /root/.cache/ms-playwright/firefox", false)]
    [TestCase("Target page, context or browser has been closed", false)]
    public void IsNetworkError_DistinguishesNetworkFromBrowserProblems(string message, bool expected)
    {
        CookieProvider.IsNetworkError(message).Should().Be(expected);
    }
}
