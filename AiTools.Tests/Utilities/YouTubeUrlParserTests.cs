namespace AiTools.Tests.Utilities;

public class YouTubeUrlParserTests
{
    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://m.youtube.com/watch?feature=share&v=aB3_dE6-gH9&t=120", "aB3_dE6-gH9")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ?si=abcdef123456&t=42", "dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/shorts/AbCdEfGhIjK?feature=share", "AbCdEfGhIjK")]
    [InlineData("https://www.youtube.com/live/1234567890_?si=xyz", "1234567890_")]
    [InlineData("https://www.youtube.com/embed/Z-y_X9w8V7u", "Z-y_X9w8V7u")]
    [InlineData("https://www.youtube.com/v/0123456789a", "0123456789a")]
    [InlineData("https://WWW.YOUTUBE.COM/WATCH?V=dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    public void GetVideoInfo_ExtractsVideoIdAndNormalizedUrl_AcrossSupportedUrlFormats(
        string inputUrl,
        string expectedVideoId)
    {
        var info = YouTubeUrlParser.GetVideoInfo(inputUrl);

        Assert.NotNull(info);
        Assert.Equal(expectedVideoId, info!.VideoId);
        Assert.Equal($"https://www.youtube.com/watch?v={expectedVideoId}", info.NormalizedUrl);
    }

    [Fact]
    public void GetVideoInfo_ExtractsFirstUrlFromSharedText()
    {
        const string sharedText = "おすすめ動画はこちら https://youtu.be/dQw4w9WgXcQ?si=test ぜひチェック！";

        var info = YouTubeUrlParser.GetVideoInfo(sharedText);

        Assert.NotNull(info);
        Assert.Equal("dQw4w9WgXcQ", info!.VideoId);
        Assert.Equal("https://www.youtube.com/watch?v=dQw4w9WgXcQ", info.NormalizedUrl);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \r\n  ")]
    [InlineData("URLのないテキスト dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/")]
    [InlineData("https://www.youtube.com/watch?v=short123")]
    [InlineData("https://youtu.be/1234567890")]
    [InlineData("https://example.com/watch?id=dQw4w9WgXcQ")]
    public void GetVideoInfo_ReturnsNull_ForInvalidOrUnsupportedInputs(string? input)
    {
        var info = YouTubeUrlParser.GetVideoInfo(input);

        Assert.Null(info);
    }

    [Fact]
    public void GenerateNormalizedUrl_FormatsStandardWatchUrl()
    {
        var url = YouTubeUrlParser.GenerateNormalizedUrl("dQw4w9WgXcQ");

        Assert.Equal("https://www.youtube.com/watch?v=dQw4w9WgXcQ", url);
    }

    [Fact]
    public void ParsedYouTubeUrl_ValidatesVideoIdLength()
    {
        var valid = new ParsedYouTubeUrl("aB3_dE6-gH9");
        Assert.Equal("aB3_dE6-gH9", valid.VideoId);
        Assert.Equal("https://www.youtube.com/watch?v=aB3_dE6-gH9", valid.NormalizedUrl);

        Assert.Throws<ArgumentException>(() => new ParsedYouTubeUrl(""));
        Assert.Throws<ArgumentException>(() => new ParsedYouTubeUrl("           "));
        Assert.Throws<ArgumentException>(() => new ParsedYouTubeUrl("1234567890"));
        Assert.Throws<ArgumentException>(() => new ParsedYouTubeUrl("123456789012"));
    }
}
