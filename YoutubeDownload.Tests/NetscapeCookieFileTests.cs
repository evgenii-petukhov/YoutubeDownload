using FluentAssertions;
using YoutubeDownload.Cookies;

namespace YoutubeDownload.Tests;

public class NetscapeCookieFileTests
{
    private static CookieSet Set(params BrowserCookie[] cookies) => new(cookies, "UA");

    [Test]
    public void Serialize_StartsWithNetscapeHeader()
    {
        NetscapeCookieFile.Serialize(Set()).Should().StartWith("# Netscape HTTP Cookie File\n");
    }

    [Test]
    public void Serialize_WritesTabSeparatedFields()
    {
        var text = NetscapeCookieFile.Serialize(Set(
            new BrowserCookie(".youtube.com", "/", "VISITOR_INFO1_LIVE", "abc", Secure: true, HttpOnly: false, Expires: 1900000000)));

        text.Split('\n')[1].Should().Be(".youtube.com\tTRUE\t/\tTRUE\t1900000000\tVISITOR_INFO1_LIVE\tabc");
    }

    [Test]
    public void Serialize_SessionCookie_UsesExpiryZero()
    {
        var text = NetscapeCookieFile.Serialize(Set(
            new BrowserCookie(".youtube.com", "/", "s", "v", Secure: false, HttpOnly: false, Expires: 0)));

        text.Split('\n')[1].Split('\t')[4].Should().Be("0");
    }

    [Test]
    public void Serialize_HttpOnlyCookie_HasHttpOnlyPrefix()
    {
        var text = NetscapeCookieFile.Serialize(Set(
            new BrowserCookie(".youtube.com", "/", "h", "v", Secure: true, HttpOnly: true, Expires: 0)));

        text.Split('\n')[1].Should().StartWith("#HttpOnly_.youtube.com\t");
    }

    [Test]
    public void Serialize_SecureFlag_MatchesCookie()
    {
        var text = NetscapeCookieFile.Serialize(Set(
            new BrowserCookie(".youtube.com", "/", "a", "v", Secure: false, HttpOnly: false, Expires: 0),
            new BrowserCookie(".youtube.com", "/", "b", "v", Secure: true, HttpOnly: false, Expires: 0)));

        var lines = text.Split('\n');
        lines[1].Split('\t')[3].Should().Be("FALSE");
        lines[2].Split('\t')[3].Should().Be("TRUE");
    }

    [Test]
    public void Serialize_HostOnlyDomain_DoesNotIncludeSubdomains()
    {
        var text = NetscapeCookieFile.Serialize(Set(
            new BrowserCookie("www.youtube.com", "/", "a", "v", Secure: false, HttpOnly: false, Expires: 0)));

        text.Split('\n')[1].Split('\t')[1].Should().Be("FALSE");
    }

    [Test]
    public void Create_WritesFileThatIsDeletedOnDispose()
    {
        var file = NetscapeCookieFile.Create(Set(
            new BrowserCookie(".youtube.com", "/", "a", "v", Secure: false, HttpOnly: false, Expires: 0)));
        var path = file.Path;

        File.Exists(path).Should().BeTrue();
        File.ReadAllText(path).Should().Be(NetscapeCookieFile.Serialize(Set(
            new BrowserCookie(".youtube.com", "/", "a", "v", Secure: false, HttpOnly: false, Expires: 0))));

        file.Dispose();

        File.Exists(path).Should().BeFalse();
        Directory.Exists(Path.GetDirectoryName(path)).Should().BeFalse();
    }

    [Test]
    public void Dispose_AfterExceptionInUsingBlock_StillDeletesFile()
    {
        string? path = null;

        var act = () =>
        {
            using var file = NetscapeCookieFile.Create(Set(
                new BrowserCookie(".youtube.com", "/", "a", "v", Secure: false, HttpOnly: false, Expires: 0)));
            path = file.Path;
            throw new InvalidOperationException("boom");
        };

        act.Should().Throw<InvalidOperationException>();
        path.Should().NotBeNull();
        File.Exists(path).Should().BeFalse();
        Directory.Exists(Path.GetDirectoryName(path)).Should().BeFalse();
    }

    [Test]
    public void Dispose_CalledTwice_DoesNotThrow()
    {
        var file = NetscapeCookieFile.Create(Set());

        file.Dispose();
        var act = file.Dispose;

        act.Should().NotThrow();
    }

    [Test]
    [Platform(Exclude = "Win")]
    [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
    public void Create_OnUnix_RestrictsFileAndDirectoryToOwner()
    {
        using var file = NetscapeCookieFile.Create(Set());

        File.GetUnixFileMode(file.Path).Should().Be(UnixFileMode.UserRead | UnixFileMode.UserWrite);
        File.GetUnixFileMode(Path.GetDirectoryName(file.Path)!).Should()
            .Be(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }
}
