namespace AiTools.Tests.Utilities;

public class MarkdownHelperTests
{
    [Fact]
    public void RemoveOuterCodeBlock_ReturnsOriginalWhenEmptyOrPlainMarkdown()
    {
        Assert.Equal(string.Empty, MarkdownHelper.RemoveOuterCodeBlock(string.Empty));

        const string plain = "### タイトル\n- 要点1\n- 要点2";
        Assert.Equal(plain, MarkdownHelper.RemoveOuterCodeBlock(plain));
    }

    [Fact]
    public void RemoveOuterCodeBlock_StripsMarkdownCodeFenceWithLf()
    {
        const string input = "```markdown\n### タイトル\n- 要点1\n```";

        var result = MarkdownHelper.RemoveOuterCodeBlock(input);

        Assert.Equal("### タイトル\n- 要点1", result);
    }

    [Fact]
    public void RemoveOuterCodeBlock_StripsCodeFenceWithCrlfAndSurroundingWhitespace()
    {
        const string input = "\r\n  ```json\r\n{\"key\": \"value\"}\r\n```  \r\n";

        var result = MarkdownHelper.RemoveOuterCodeBlock(input);

        Assert.Equal("{\"key\": \"value\"}", result);
    }

    [Fact]
    public void RemoveOuterCodeBlock_StripsBareFenceWithoutLanguage()
    {
        const string input = "```\n本文テキスト\n```";

        var result = MarkdownHelper.RemoveOuterCodeBlock(input);

        Assert.Equal("本文テキスト", result);
    }

    [Theory]
    [InlineData("```markdown\n```")]
    [InlineData("```markdown\r\n```")]
    [InlineData("```markdown\r```")]
    public void RemoveOuterCodeBlock_ReturnsEmptyForEmptyCodeBlock(string input)
    {
        Assert.Equal(string.Empty, MarkdownHelper.RemoveOuterCodeBlock(input));
    }

    [Fact]
    public void RemoveOuterCodeBlock_PreservesInnerCodeBlockWhenOuterFenceIsLonger()
    {
        const string input = "````markdown\n### 例\n```csharp\nvar x = 1;\n```\n````";

        var result = MarkdownHelper.RemoveOuterCodeBlock(input);

        Assert.Equal("### 例\n```csharp\nvar x = 1;\n```", result);
    }

    [Fact]
    public void RemoveOuterCodeBlock_PreservesInnerBacktickBlockWhenOuterFenceIsTilde()
    {
        const string input = "~~~markdown\n### 例\n```csharp\nvar x = 1;\n```\n~~~";

        var result = MarkdownHelper.RemoveOuterCodeBlock(input);

        Assert.Equal("### 例\n```csharp\nvar x = 1;\n```", result);
    }

    [Fact]
    public void RemoveOuterCodeBlock_DoesNotStripMultipleSeparateCodeBlocks()
    {
        const string input = "```markdown\nブロック1\n```\n\n間の文章\n\n```markdown\nブロック2\n```";

        var result = MarkdownHelper.RemoveOuterCodeBlock(input);

        Assert.Equal(input, result);
    }

    [Fact]
    public void RemoveOuterCodeBlock_DoesNotStripWhenTextExistsOutsideFence()
    {
        const string input = "前置き\n```markdown\n本文\n```";

        var result = MarkdownHelper.RemoveOuterCodeBlock(input);

        Assert.Equal(input, result);
    }

    [Fact]
    public void RemoveOuterCodeBlock_DoesNotStripInlineBackticksOnFirstLine()
    {
        const string input = "```inline```\n本文\n```";

        var result = MarkdownHelper.RemoveOuterCodeBlock(input);

        Assert.Equal(input, result);
    }

    [Fact]
    public void RemoveOuterCodeBlock_DoesNotStripUnclosedCodeBlock()
    {
        const string input = "```markdown\n閉じフェンスのない本文";

        var result = MarkdownHelper.RemoveOuterCodeBlock(input);

        Assert.Equal(input, result);
    }

    [Fact]
    public void PrepareText_RemovesOuterMarkdownCodeBlockAndNormalizesContent()
    {
        const string input = """
            ```markdown
            ### タイトル

            - **要点1**内容(01:23)[1]
            ```
            """;

        var result = TextCleaner.PrepareText(input);

        Assert.DoesNotContain("```", result);
        Assert.StartsWith("### タイトル", result);
        Assert.Contains("**要点1**内容", result);
        Assert.DoesNotContain("01:23", result);
        Assert.DoesNotContain("[1]", result);
    }

    [Theory]
    [InlineData("これは**「重要」**な話です", "これは<strong>「重要」</strong>な話です")]
    [InlineData("**キーワード：**説明", "<strong>キーワード：</strong>説明")]
    [InlineData("**1. 見出し（補足）**本文", "<strong>1. 見出し（補足）</strong>本文")]
    [InlineData("これは**(重要)**な話です", "これは<strong>(重要)</strong>な話です")]
    [InlineData("テスト**100%**達成", "テスト<strong>100%</strong>達成")]
    [InlineData("**「A」**と**「B」**", "<strong>「A」</strong>と<strong>「B」</strong>")]
    [InlineData("**重要！**次に進む", "<strong>重要！</strong>次に進む")]
    public void MarkdownPipeline_RendersCjkFriendlyBoldWithoutExtraSpaces(string markdown, string expectedHtmlFragment)
    {
        var html = Markdown.ToHtml(markdown, MarkdownHelper.MarkdownPipeline);

        Assert.Contains(expectedHtmlFragment, html);
    }

    [Theory]
    [InlineData("これは**「重要」**な話です", "これは「重要」な話です")]
    [InlineData("**キーワード：**説明", "キーワード：説明")]
    [InlineData("これは**(重要)**な話です", "これは(重要)な話です")]
    public void ToPlainText_StripsCjkFriendlyBoldMarkers(string markdown, string expectedPlainText)
    {
        var plainText = MarkdownHelper.ToPlainText(markdown).Trim();

        Assert.Equal(expectedPlainText, plainText);
    }

    [Theory]
    [InlineData("<script>alert('xss')</script>", "&lt;script&gt;alert('xss')&lt;/script&gt;")]
    [InlineData("<div>ブロック</div>", "&lt;div&gt;ブロック&lt;/div&gt;")]
    [InlineData("インライン<span>タグ</span>と<注意>", "&lt;span&gt;タグ&lt;/span&gt;と&lt;注意&gt;")]
    public void MarkdownPipeline_DisablesRawHtmlAndEscapesTags(string markdown, string expectedEscapedFragment)
    {
        var html = Markdown.ToHtml(markdown, MarkdownHelper.MarkdownPipeline);

        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain("<div>", html);
        Assert.DoesNotContain("<span>", html);
        Assert.Contains(expectedEscapedFragment, html);
    }

    [Fact]
    public void ToPlainText_PreservesAngleBracketTextWhenHtmlIsDisabled()
    {
        const string input = "List<string>と<注意>を確認";

        var plainText = MarkdownHelper.ToPlainText(input).Trim();

        Assert.Equal("List<string>と<注意>を確認", plainText);
    }

    [Theory]
    [InlineData("**太字**タイトル\r\n2行目", 10, "太字タイトル2行目")]
    [InlineData("123456789012345", 10, "1234567890...")]
    [InlineData("1234567890", 10, "1234567890")]
    public void ToShortPlainText_StripsMarkdownAndNewLinesAndTruncates(string input, int length, string expected)
    {
        Assert.Equal(expected, MarkdownHelper.ToShortPlainText(input, length));
    }
}
