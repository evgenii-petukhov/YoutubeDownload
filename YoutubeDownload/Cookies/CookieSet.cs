namespace YoutubeDownload.Cookies;

/// <summary>One browser cookie. Expires is a Unix timestamp in seconds; 0 means a session cookie.</summary>
public sealed record BrowserCookie(
    string Domain,
    string Path,
    string Name,
    string Value,
    bool Secure,
    bool HttpOnly,
    long Expires)
{
    // Cookie values are secrets: never let them reach logs or the console.
    public override string ToString() => $"BrowserCookie {{ Domain = {Domain}, Name = {Name}, Value = *** }}";
}

/// <summary>Cookies and the matching user agent obtained from one browser session.</summary>
public sealed record CookieSet(IReadOnlyList<BrowserCookie> Cookies, string UserAgent)
{
    public override string ToString() => $"CookieSet {{ Count = {Cookies.Count} }}";
}
