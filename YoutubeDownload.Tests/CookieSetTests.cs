using FluentAssertions;
using YoutubeDownload.Cookies;

namespace YoutubeDownload.Tests;

public class CookieSetTests
{
    private const string Secret = "s3cr3t-cookie-value";

    private static readonly BrowserCookie Cookie =
        new(".youtube.com", "/", "SID", Secret, Secure: true, HttpOnly: true, Expires: 0);

    [Test]
    public void BrowserCookie_ToString_DoesNotRevealValue()
    {
        Cookie.ToString().Should().NotContain(Secret).And.Contain("SID");
    }

    [Test]
    public void CookieSet_ToString_DoesNotRevealCookiesOrUserAgent()
    {
        var text = new CookieSet([Cookie], "Mozilla/5.0 test-agent").ToString();

        text.Should().NotContain(Secret).And.NotContain("test-agent");
    }
}
