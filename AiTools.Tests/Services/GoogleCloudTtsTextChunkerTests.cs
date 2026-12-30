namespace AiTools.Tests.Services;

public class GoogleCloudTtsTextChunkerTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   \r\n\t  ")]
    [InlineData("\n\n\n")]
    public void SplitIntoChunks_ReturnsEmptyList_ForWhitespaceInput(string input)
    {
        Assert.Empty(GoogleCloudTtsTextChunker.SplitIntoChunks(input));
    }

    [Fact]
    public void SplitIntoChunks_NormalizesNewlinesAndPreservesParagraphBreaks()
    {
        const string input = "一文目。\r\n二文目！\n三文目\r四文目?\n   \n第二段落です。";

        var chunks = GoogleCloudTtsTextChunker.SplitIntoChunks(input);

        var chunk = Assert.Single(chunks);
        Assert.Equal("一文目。二文目！三文目。四文目?\n\n第二段落です。", chunk);
    }

    [Fact]
    public void SplitIntoChunks_HandlesClosingBracketsAndConsecutivePunctuationWithoutBadSplits()
    {
        // 閉じ括弧直後の単独改行に句点を重複補完しないこと
        const string newlineInput = "「こんにちは。」\n次の文です。\n（補足！）\n最後の文。";
        var single = Assert.Single(GoogleCloudTtsTextChunker.SplitIntoChunks(newlineInput));
        Assert.Equal("「こんにちは。」次の文です。（補足！）最後の文。", single);

        // チャンク境界でも連続感嘆符や閉じ括弧の途中で分割されないこと
        var quotedSentence = "「" + new string('あ', 90) + "！？」";
        var longText = string.Concat(Enumerable.Repeat(quotedSentence, 30));
        var chunks = GoogleCloudTtsTextChunker.SplitIntoChunks(longText);

        Assert.True(chunks.Count >= 2);
        foreach (var chunk in chunks)
        {
            Assert.True(Encoding.UTF8.GetByteCount(chunk) <= GoogleCloudTtsTextChunker.MaxApiBytes);
            Assert.StartsWith("「", chunk);
            Assert.EndsWith("！？」", chunk);
        }

        Assert.Equal(longText, string.Concat(chunks));
    }

    [Fact]
    public void SplitIntoChunks_PreservesSpecialCharactersWithoutXmlEscaping()
    {
        const string input = "A < B & C > \"D\"、'E'。";

        var chunks = GoogleCloudTtsTextChunker.SplitIntoChunks(input);

        var chunk = Assert.Single(chunks);
        Assert.Equal(input, chunk);
    }

    [Fact]
    public void SplitIntoChunks_SplitsLongParagraphAcrossChunksWithinByteLimit()
    {
        var sentence = new string('あ', 95) + "。";
        var longParagraph = string.Concat(Enumerable.Repeat(sentence, 30));

        var chunks = GoogleCloudTtsTextChunker.SplitIntoChunks(longParagraph);

        Assert.True(chunks.Count >= 2);
        foreach (var chunk in chunks)
        {
            Assert.True(
                Encoding.UTF8.GetByteCount(chunk) <= GoogleCloudTtsTextChunker.MaxApiBytes,
                $"チャンクが上限バイト数を超過しました: {Encoding.UTF8.GetByteCount(chunk)}");
            Assert.DoesNotContain("\n", chunk);
        }

        Assert.Equal(longParagraph, string.Concat(chunks));
    }

    [Fact]
    public void SplitIntoChunks_SplitsAcrossMultipleParagraphsWithinByteLimit()
    {
        var paragraph = new string('い', 100) + "。";
        var text = string.Join("\n\n", Enumerable.Repeat(paragraph, 25));

        var chunks = GoogleCloudTtsTextChunker.SplitIntoChunks(text);

        Assert.True(chunks.Count >= 2);
        int totalParagraphs = 0;
        foreach (var chunk in chunks)
        {
            Assert.True(Encoding.UTF8.GetByteCount(chunk) <= GoogleCloudTtsTextChunker.MaxApiBytes);
            Assert.False(chunk.StartsWith('\n'));
            Assert.False(chunk.EndsWith('\n'));
            totalParagraphs += chunk.Split("\n\n").Length;
        }

        Assert.Equal(25, totalParagraphs);
    }

    [Fact]
    public void SplitIntoChunks_ThrowsInvalidOperationException_WhenSingleSentenceExceedsByteLimit()
    {
        var tooLongSentence = new string('う', 2000);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            GoogleCloudTtsTextChunker.SplitIntoChunks(tooLongSentence));

        Assert.Contains("1文が長すぎてAPI制限を超えています", ex.Message);
    }
}
