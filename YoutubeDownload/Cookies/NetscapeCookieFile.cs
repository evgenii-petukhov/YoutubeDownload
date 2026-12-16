using System.Text;

namespace YoutubeDownload.Cookies;

/// <summary>
/// A temporary cookie file in the Netscape format that yt-dlp reads with --cookies.
/// Disposing deletes the file and its directory.
/// </summary>
public sealed class NetscapeCookieFile : IDisposable
{
    private readonly string _directory;

    public string Path { get; }

    private NetscapeCookieFile(string directory, string path)
    {
        _directory = directory;
        Path = path;
    }

    public static NetscapeCookieFile Create(CookieSet cookies)
    {
        var directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ytdl-" + Guid.NewGuid().ToString("N"));
        var path = System.IO.Path.Combine(directory, "cookies.txt");

        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(directory);
        }
        else
        {
            Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        var file = new NetscapeCookieFile(directory, path);
        try
        {
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows())
            {
                options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            }

            using var writer = new StreamWriter(path, new UTF8Encoding(false), options);
            writer.Write(Serialize(cookies));
            return file;
        }
        catch
        {
            file.Dispose();
            throw;
        }
    }

    public static string Serialize(CookieSet cookies)
    {
        var sb = new StringBuilder();
        sb.Append("# Netscape HTTP Cookie File\n");

        foreach (var c in cookies.Cookies)
        {
            var domain = c.HttpOnly ? "#HttpOnly_" + c.Domain : c.Domain;
            var includeSubdomains = c.Domain.StartsWith('.') ? "TRUE" : "FALSE";
            var secure = c.Secure ? "TRUE" : "FALSE";
            sb.Append(domain).Append('\t')
              .Append(includeSubdomains).Append('\t')
              .Append(c.Path).Append('\t')
              .Append(secure).Append('\t')
              .Append(c.Expires).Append('\t')
              .Append(c.Name).Append('\t')
              .Append(c.Value).Append('\n');
        }

        return sb.ToString();
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
