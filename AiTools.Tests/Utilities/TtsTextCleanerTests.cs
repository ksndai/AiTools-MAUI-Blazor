namespace AiTools.Tests.Utilities;

public class TtsTextCleanerTests
{
    [Fact]
    public void CleanMarkdownForTts_ReturnsEmptyForEmptyString()
    {
        Assert.Equal(string.Empty, TtsTextCleaner.CleanMarkdownForTts(string.Empty));
    }

    [Fact]
    public void CleanMarkdownForTts_RemovesMarkdownFormattingAndEmojis()
    {
        const string input = "## 見出しテスト\n**重要なポイント**と[リンク](https://example.com)を確認😀✨";

        var result = TtsTextCleaner.CleanMarkdownForTts(input);

        Assert.DoesNotContain("##", result);
        Assert.DoesNotContain("**", result);
        Assert.DoesNotContain("😀", result);
        Assert.DoesNotContain("✨", result);
        Assert.Contains("見出しテスト", result);
        Assert.Contains("重要なポイント", result);
    }

    [Fact]
    public void CleanMarkdownForTts_ProtectsNumberedListAndReplacesColonsAndDashesWithCommas()
    {
        const string input = "1. 項目：説明―補足\n2. 次の項目—詳細";

        var result = TtsTextCleaner.CleanMarkdownForTts(input);

        Assert.Contains("1、", result);
        Assert.Contains("2、", result);
        Assert.DoesNotContain("：", result);
        Assert.DoesNotContain("―", result);
        Assert.DoesNotContain("—", result);
        Assert.Contains("項目、説明、補足", result);
        Assert.Contains("次の項目、詳細", result);
    }

    [Fact]
    public void CleanMarkdownForTts_PreservesNumericTimeColonsAndRemovesTimestampsAndCitations()
    {
        const string input = "集合は12:30です。(01:23) 参考資料[1]を確認してください。";

        var result = TtsTextCleaner.CleanMarkdownForTts(input);

        Assert.Contains("12:30", result);
        Assert.DoesNotContain("01:23", result);
        Assert.DoesNotContain("[1]", result);
    }
}
