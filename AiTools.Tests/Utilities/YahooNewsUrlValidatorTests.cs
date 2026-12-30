namespace AiTools.Tests.Utilities;

public class YahooNewsUrlValidatorTests
{
    [Theory]
    [InlineData(
        "https://news.yahoo.co.jp/articles/0123456789abcdef0123456789abcdef01234567",
        "https://news.yahoo.co.jp/articles/0123456789abcdef0123456789abcdef01234567")]
    [InlineData(
        "http://news.yahoo.co.jp/articles/abc123def456",
        "http://news.yahoo.co.jp/articles/abc123def456")]
    [InlineData(
        "https://news.yahoo.co.jp/articles/abc123def456?page=2&source=rss",
        "https://news.yahoo.co.jp/articles/abc123def456")]
    [InlineData(
        "https://news.yahoo.co.jp/articles/abc123def456/comments",
        "https://news.yahoo.co.jp/articles/abc123def456")]
    [InlineData(
        "https://news.yahoo.co.jp/articles/abc123def456/images/000",
        "https://news.yahoo.co.jp/articles/abc123def456")]
    [InlineData(
        "https://NEWS.YAHOO.CO.JP/ARTICLES/ABC123",
        "https://NEWS.YAHOO.CO.JP/ARTICLES/ABC123")]
    public void GetValidUrl_ReturnsNormalizedArticleUrl_ForDirectArticleUrls(string input, string expected)
    {
        var actual = YahooNewsUrlValidator.GetValidUrl(input);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void GetValidUrl_ExtractsUrlFromSharedTextWithSurroundingContent()
    {
        const string sharedText = """
            注目のニュース記事タイトル（Yahoo!ニュース）
            https://news.yahoo.co.jp/articles/deadbeef1234?source=sns
            ぜひ読んでください
            """;

        var actual = YahooNewsUrlValidator.GetValidUrl(sharedText);

        Assert.Equal("https://news.yahoo.co.jp/articles/deadbeef1234", actual);
    }

    [Theory]
    // 単一エンコードの approach リダイレクト
    [InlineData(
        "https://approach.yahoo.co.jp/r/QUyHCH?src=https%3A%2F%2Fnews.yahoo.co.jp%2Farticles%2Fabc123def456%3Fsource%3Dapp&preview=auto",
        "https://news.yahoo.co.jp/articles/abc123def456")]
    // 多重エンコード（2重）の approach リダイレクト
    [InlineData(
        "https://approach.yahoo.co.jp/r/QUyHCH?src=https%253A%252F%252Fnews.yahoo.co.jp%252Farticles%252Fmulti789%252Fcomments",
        "https://news.yahoo.co.jp/articles/multi789")]
    // 大文字ホスト名の approach リダイレクト
    [InlineData(
        "https://APPROACH.YAHOO.CO.JP/r/test?src=https%3A%2F%2Fnews.yahoo.co.jp%2Farticles%2Fupper999",
        "https://news.yahoo.co.jp/articles/upper999")]
    public void GetValidUrl_UnwrapsApproachRedirectUrlsIncludingMultiEncodedSrc(string input, string expected)
    {
        var actual = YahooNewsUrlValidator.GetValidUrl(input);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \r\n\t  ")]
    [InlineData("URLが含まれていないテキスト")]
    [InlineData("https://example.com/articles/abc123")]
    [InlineData("https://news.yahoo.co.jp/")]
    [InlineData("https://news.yahoo.co.jp/articles/")]
    [InlineData("https://news.yahoo.co.jp/pickup/6500000")]
    [InlineData("https://approach.yahoo.co.jp/r/QUyHCH?preview=auto")]
    [InlineData("https://approach.yahoo.co.jp/r/QUyHCH?src=https%3A%2F%2Fexample.com%2Fother")]
    public void GetValidUrl_ReturnsNull_ForInvalidOrNonArticleInputs(string? input)
    {
        var actual = YahooNewsUrlValidator.GetValidUrl(input);

        Assert.Null(actual);
    }
}
