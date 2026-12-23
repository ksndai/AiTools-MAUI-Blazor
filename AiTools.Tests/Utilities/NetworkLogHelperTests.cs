namespace AiTools.Tests.Utilities;

public class NetworkLogHelperTests
{
    [Theory]
    [InlineData(
        "https://generativelanguage.googleapis.com/v1beta/models?key=AIzaSyD1234567890abcd",
        "https://generativelanguage.googleapis.com/v1beta/models?key=...abcd")]
    [InlineData(
        "https://example.com/api?page=1&key=SECRET_API_KEY_9876&lang=ja",
        "https://example.com/api?page=1&key=...9876&lang=ja")]
    [InlineData(
        "https://example.com/api?KEY=UPPERCASE_KEY_4321",
        "https://example.com/api?KEY=...4321")]
    [InlineData(
        "https://example.com/api?key=short",
        "https://example.com/api?key=********")]
    public void SanitizeUrl_MasksApiKeyQueryParameter(string input, string expected)
    {
        var actual = NetworkLogHelper.SanitizeUrl(input);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData(
        "https://news.yahoo.co.jp/articles/abc123?page=2&order=newer",
        "https://news.yahoo.co.jp/articles/abc123?page=2&order=newer")]
    public void SanitizeUrl_HandlesNullEmptyAndUrlsWithoutKey(string? input, string expected)
    {
        var actual = NetworkLogHelper.SanitizeUrl(input);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void MaskSecret_MasksShortOrBlankSecretsCompletely_AndKeepsLastFourCharsForLongSecrets()
    {
        Assert.Equal("********", NetworkLogHelper.MaskSecret(null));
        Assert.Equal("********", NetworkLogHelper.MaskSecret("   "));
        Assert.Equal("********", NetworkLogHelper.MaskSecret("1234567"));
        Assert.Equal("...5678", NetworkLogHelper.MaskSecret("12345678"));
    }
}
