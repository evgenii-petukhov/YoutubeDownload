using System.Text.RegularExpressions;

namespace YoutubeDownload.Cli;

public static partial class VideoUrlValidator
{
    private static readonly string[] YouTubeHosts = ["youtube.com", "www.youtube.com", "m.youtube.com"];

    [GeneratedRegex("^[A-Za-z0-9_-]{11}$")]
    private static partial Regex VideoIdPattern();

    /// <summary>
    /// Accepts single-video YouTube URLs over https and normalises them to
    /// https://www.youtube.com/watch?v=ID. Playlist-only, channel and non-YouTube URLs are rejected.
    /// </summary>
    public static bool TryParse(string? raw, out Uri url)
    {
        url = null!;

        if (string.IsNullOrWhiteSpace(raw)
            || !Uri.TryCreate(raw.Trim(), UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        var host = uri.Host.ToLowerInvariant();
        string? id = null;

        if (YouTubeHosts.Contains(host))
        {
            if (uri.AbsolutePath == "/watch")
            {
                id = GetQueryValue(uri.Query, "v");
            }
            else if (uri.AbsolutePath.StartsWith("/shorts/", StringComparison.Ordinal))
            {
                id = uri.AbsolutePath["/shorts/".Length..].TrimEnd('/');
            }
        }
        else if (host == "youtu.be")
        {
            id = uri.AbsolutePath.Trim('/');
        }

        if (id is null || !VideoIdPattern().IsMatch(id))
        {
            return false;
        }

        url = new Uri($"https://www.youtube.com/watch?v={id}");
        return true;
    }

    private static string? GetQueryValue(string query, string key)
    {
        foreach (var part in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=', 2);
            if (kv[0] == key)
            {
                return kv.Length == 2 ? Uri.UnescapeDataString(kv[1]) : null;
            }
        }

        return null;
    }
}
