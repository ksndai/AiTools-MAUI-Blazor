namespace AiTools.Tests.Utilities;

public class TranscriptFormatterTests
{
    [Fact]
    public void Format_ReturnsEmptyString_WhenSegmentsAreNullEmptyOrAllEmptyText()
    {
        Assert.Equal(string.Empty, TranscriptFormatter.Format(null));
        Assert.Equal(string.Empty, TranscriptFormatter.Format([]));
        Assert.Equal(string.Empty, TranscriptFormatter.Format([new("spk:0", null), new("spk:1", "")]));
    }

    [Fact]
    public void Format_FormatsSpeakerLabelsAndGroupsConsecutiveSameSpeakerSegments()
    {
        var segments = new TranscriptSegment[]
        {
            new("spk:0", "こんにちは"),
            new("speaker_0", "、テストです。"),
            new("spk:1", "よろしくお願いします!"),
            new(null, "誰かの発言"),
            new("Host", "司会です?")
        };

        var actual = TranscriptFormatter.Format(segments);
        var lines = actual.Replace("\r\n", "\n").Split('\n');

        Assert.Equal(4, lines.Length);
        Assert.Equal("**[話者1]** こんにちは、テストです。", lines[0]);
        Assert.Equal("**[話者2]** よろしくお願いします！", lines[1]);
        Assert.Equal("**[話者未特定]** 誰かの発言", lines[2]);
        Assert.Equal("**[Host]** 司会です？", lines[3]);
    }

    [Fact]
    public void Format_AppliesSmartSpacingBetweenAsciiTokens_WithoutAddingExtraSpacesForJapanese()
    {
        var segments = new TranscriptSegment[]
        {
            new("Host", "Hello"),
            new("Host", "world"),
            new("Host", "!"),
            new("Host", "How"),
            new("Host", "are"),
            new("Host", "(you)"),
            new("Host", "today?"),
            new("spk:0", "今日は"),
            new("spk:0", "AI"),
            new("spk:0", "について"),
            new("spk:0", "話します。")
        };

        var actual = TranscriptFormatter.Format(segments);
        var lines = actual.Replace("\r\n", "\n").Split('\n');

        Assert.Equal(2, lines.Length);
        // 英語のみの行は ! や ? が全角化されないこと
        Assert.Equal("**[Host]** Hello world! How are (you) today?", lines[0]);
        // 日本語行は不要なスペースを入れずに連結されること
        Assert.Equal("**[話者1]** 今日はAIについて話します。", lines[1]);
    }

    [Fact]
    public void Format_DoesNotDoubleInsertSpacesWhenSegmentAlreadyHasWhitespace()
    {
        var segments = new TranscriptSegment[]
        {
            new("Host", "Hello "),
            new("Host", "world")
        };

        Assert.Equal("**[Host]** Hello world", TranscriptFormatter.Format(segments));
    }

    [Fact]
    public void Format_NormalizesJapaneseLinesWidth_AndKeepsAsciiOnlyLinesUnchanged()
    {
        var segments = new TranscriptSegment[]
        {
            new("Host", "Version 1.0! Ready?"),
            new("spk:0", "バージョン１．０! 準備OK?")
        };

        var actual = TranscriptFormatter.Format(segments);
        var lines = actual.Replace("\r\n", "\n").Split('\n');

        Assert.Equal("**[Host]** Version 1.0! Ready?", lines[0]);
        Assert.Equal("**[話者1]** バージョン1.0！ 準備OK？", lines[1]);
    }
}
