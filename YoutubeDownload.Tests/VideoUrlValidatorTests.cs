using FluentAssertions;
using YoutubeDownload.Cli;

namespace YoutubeDownload.Tests;

public class VideoUrlValidatorTests
{
    private const string Normalised = "https://www.youtube.com/watch?v=dQw4w9WgXcQ";

    [TestCase("https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [TestCase("https://youtube.com/watch?v=dQw4w9WgXcQ")]
    [TestCase("https://m.youtube.com/watch?v=dQw4w9WgXcQ")]
    [TestCase("https://www.youtube.com/watch?v=dQw4w9WgXcQ&list=PL123&t=42s")]
    [TestCase("https://www.youtube.com/watch?list=PL123&v=dQw4w9WgXcQ")]
    [TestCase("https://youtu.be/dQw4w9WgXcQ")]
    [TestCase("https://youtu.be/dQw4w9WgXcQ?si=abc")]
    [TestCase("https://www.youtube.com/shorts/dQw4w9WgXcQ")]
    [TestCase("  https://www.youtube.com/watch?v=dQw4w9WgXcQ  ")]
    public void TryParse_AcceptedForms_AreNormalisedToWatchUrl(string raw)
    {
        VideoUrlValidator.TryParse(raw, out var url).Should().BeTrue();
        url.AbsoluteUri.Should().Be(Normalised);
    }
}
