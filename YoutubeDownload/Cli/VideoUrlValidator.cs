using System.Text.RegularExpressions;
using YoutubeDownload.Results;

namespace YoutubeDownload.Cli;

public static partial class VideoUrlValidator
{
    private static readonly string[] YouTubeHosts = ["youtube.com", "www.youtube.com", "m.youtube.com"];

    [GeneratedRegex("^[A-Za-z0-9_-]{11}$")]
    private static partial Regex VideoIdPattern();

    public const string Usage = "Usage: YoutubeDownload <youtube-video-url>";

    /// <summary>Validates the command line arguments and returns the normalised video URL.</summary>
    /// <exception cref="DownloadException">With <see cref="FailureKind.InvalidInput"/> when the arguments are missing or invalid.</exception>
    public static Uri Validate(string[] args)
    {
        if (args.Length == 0)
        {
            throw new DownloadException(FailureKind.InvalidInput, $"No video URL given. {Usage}");
        }

        if (args.Length > 1)
        {
            throw new DownloadException(FailureKind.InvalidInput, $"Expected exactly one argument but got {args.Length}. {Usage}");
        }

        if (!TryParse(args[0], out var url))
        {
            throw new DownloadException(
                FailureKind.InvalidInput,
                $"'{args[0]}' is not a supported YouTube video URL (https watch, youtu.be or shorts links only; playlists and channels are not supported). {Usage}");
        }

        return url;
    }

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
