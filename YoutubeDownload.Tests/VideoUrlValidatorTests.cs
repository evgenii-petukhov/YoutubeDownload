using FluentAssertions;
using YoutubeDownload.Cli;
using YoutubeDownload.Results;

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

    [TestCase("http://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [TestCase("https://example.com/watch?v=dQw4w9WgXcQ")]
    [TestCase("https://www.youtube.com.evil.com/watch?v=dQw4w9WgXcQ")]
    [TestCase("https://www.youtube.com/playlist?list=PL1234567890")]
    [TestCase("https://www.youtube.com/@somechannel")]
    [TestCase("https://www.youtube.com/watch")]
    [TestCase("https://www.youtube.com/watch?v=short")]
    [TestCase("https://youtu.be/")]
    [TestCase("not a url")]
    [TestCase("dQw4w9WgXcQ")]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public void TryParse_RejectedInputs_ReturnFalse(string? raw)
    {
        VideoUrlValidator.TryParse(raw, out _).Should().BeFalse();
    }

    [Test]
    public void Validate_NoArguments_ThrowsInvalidInputWithUsage()
    {
        var act = () => VideoUrlValidator.Validate([]);

        var ex = act.Should().Throw<DownloadException>().Which;
        ex.Kind.Should().Be(FailureKind.InvalidInput);
        ex.Message.Should().Contain("Usage:");
    }

    [Test]
    public void Validate_TwoArguments_ThrowsInvalidInput()
    {
        var act = () => VideoUrlValidator.Validate([Normalised, Normalised]);

        act.Should().Throw<DownloadException>().Which.Kind.Should().Be(FailureKind.InvalidInput);
    }

    [Test]
    public void Validate_NonYouTubeUrl_ThrowsInvalidInputNamingTheArgument()
    {
        var act = () => VideoUrlValidator.Validate(["https://example.com/x"]);

        var ex = act.Should().Throw<DownloadException>().Which;
        ex.Kind.Should().Be(FailureKind.InvalidInput);
        ex.Message.Should().Contain("https://example.com/x");
    }

    [Test]
    public void Validate_ValidUrl_ReturnsNormalisedUri()
    {
        VideoUrlValidator.Validate(["https://youtu.be/dQw4w9WgXcQ"]).AbsoluteUri.Should().Be(Normalised);
    }
}
