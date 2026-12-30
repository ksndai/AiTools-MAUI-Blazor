namespace AiTools.Tests.Utilities;

public class TextCleanerTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("ＡＢＣ１２３ａｂｃ", "ABC123abc")]
    [InlineData("５０％：テスト；Ａ，Ｂ．Ｃ／Ｄ－Ｅ", "50%:テスト;A,B.C/D-E")]
    [InlineData("すごい!本当?", "すごい！本当？")]
    [InlineData("![alt](https://example.com/img.png?a=1&b=2) すごい!", "![alt](https://example.com/img.png?a=1&b=2) すごい！")]
    [InlineData("参考 https://example.com/watch?v=ABC123&q=test 見てね!?", "参考 https://example.com/watch?v=ABC123&q=test 見てね！？")]
    [InlineData("__URL_PLACEHOLDER_0__ https://example.com/?a=1&b=2 !", "__URL_PLACEHOLDER_0__ https://example.com/?a=1&b=2 ！")]
    public void NormalizeTextWidth_NormalizesFullWidthAndPunctuation_WhilePreservingUrlsAndMarkdownImages(
        string? input,
        string expected)
    {
        Assert.Equal(expected, TextCleaner.NormalizeTextWidth(input));
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("導入 [01:23] 説明", "導入  説明")]
    [InlineData("開始(1:02:03)終了", "開始終了")]
    [InlineData("【00:05.500】見出し", "見出し")]
    [InlineData("（参照 12:34,56 付近）本文", "本文")]
    // 開き括弧と閉じ括弧が不一致なら除去しない
    [InlineData("[01:23) そのまま", "[01:23) そのまま")]
    // 秒が60以上は無効なタイムスタンプなので除去しない
    [InlineData("[01:60] そのまま", "[01:60] そのまま")]
    public void RemoveTimestamps_RemovesValidBracketedTimestampsOnly(string input, string expected)
    {
        Assert.Equal(expected, TextCleaner.RemoveTimestamps(input));
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("本文[1]と詳細[[2]]です。", "本文と詳細です。")]
    [InlineData("参照[出典A]なし", "参照なし")]
    public void RemoveCitations_RemovesSingleAndDoubleBracketCitations(string input, string expected)
    {
        Assert.Equal(expected, TextCleaner.RemoveCitations(input));
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("  一行目\r\n  二行目\t\t三行目  ", "一行目 二行目 三行目")]
    public void ToSingleLine_CollapsesWhitespaceAndTrims(string? input, string expected)
    {
        Assert.Equal(expected, TextCleaner.ToSingleLine(input));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("URLなしのテキスト", false)]
    [InlineData("詳細は https://example.com/path へ", true)]
    [InlineData("HTTP://EXAMPLE.COM", true)]
    public void ContainsUrl_DetectsHttpAndHttpsUrls(string? input, bool expected)
    {
        Assert.Equal(expected, TextCleaner.ContainsUrl(input));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("   ", null)]
    [InlineData("URLなし", null)]
    [InlineData("1つ目 https://first.example.com/a?x=1 2つ目 https://second.example.com/b", "https://first.example.com/a?x=1")]
    public void ExtractFirstUrl_ReturnsFirstValidUrlOrNull(string? input, string? expected)
    {
        Assert.Equal(expected, TextCleaner.ExtractFirstUrl(input));
    }

    [Fact]
    public void Normalize_UnifiesNewlinesConvertsDecorativeLinesStripsLeadingSpacesAndCompressesBlankLines()
    {
        const string input = "  　行頭スペース１２３\r\n===\r\n\tタブ付き!\r\n\r\n\r\n\r\n末尾?\r\n";

        var actual = TextCleaner.Normalize(input);

        Assert.Equal("行頭スペース123\n\n---\n\nタブ付き！\n\n末尾？", actual);
    }

    [Fact]
    public void PrepareText_RemovesOuterCodeBlockTimestampsCitationsAndNormalizesWidth()
    {
        const string input = "```markdown\n見出し１[01:23][1]\nテスト!\n```";

        var actual = TextCleaner.PrepareText(input);

        Assert.Equal("見出し1\nテスト！", actual);
    }

    [Fact]
    public void PrepareJson_RemovesOnlyOuterCodeBlockAndWhitespace_PreservingJsonArrays()
    {
        Assert.Equal(string.Empty, TextCleaner.PrepareJson("   "));

        const string input = """
              ```json
              {"dialogues":[{"speaker":"Female","dialogue":"12:30 テスト?"}]}
              ```
            """;

        var actual = TextCleaner.PrepareJson(input);

        Assert.Equal("""{"dialogues":[{"speaker":"Female","dialogue":"12:30 テスト?"}]}""", actual);
    }

    [Fact]
    public void ProcessComment_DecodesHtmlStripsMarkdownAndTimestamps_AndRejectsUrlsOrEmpty()
    {
        Assert.Null(TextCleaner.ProcessComment(null));
        Assert.Null(TextCleaner.ProcessComment("   "));
        Assert.Null(TextCleaner.ProcessComment("スパム https://spam.example.com です"));
        Assert.Null(TextCleaner.ProcessComment("[00:10]"));

        var actual = TextCleaner.ProcessComment("  **重要** &amp; テスト１２３ [01:23]!  ");
        Assert.Equal("重要 & テスト123 ！", actual);
    }

    [Fact]
    public void NormalizeTranscript_NormalizesJapaneseLinesOnlyAndPreservesParagraphBreaks()
    {
        Assert.Equal(string.Empty, TextCleaner.NormalizeTranscript("   "));

        const string input = "  Hello World! Ready?  \r\n\r\n\r\n  ＡＩテスト１００％!本当? \r\n\n  次の段落  ";
        var actual = TextCleaner.NormalizeTranscript(input);

        Assert.Equal("Hello World! Ready?\n\nAIテスト100%！本当？\n\n次の段落", actual);
    }
}
