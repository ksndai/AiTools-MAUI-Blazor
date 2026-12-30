namespace AiTools.Tests.Services;

public class AiContentResponseParseTests
{
    [Fact]
    public void ParsePodcastDialogue_ParsesValidJsonCaseInsensitivelyAndSkipsEmptyEntries()
    {
        var timestamp = new DateTime(2026, 6, 1, 15, 0, 0);
        const string json = """
            {
              "dialogues": [
                { "progress": "[導入][1/5][1/55]", "speaker": "female", "dialogue": "こんにちは" },
                { "progress": "[導入][2/5][2/55]", "speaker": "Male", "dialogue": "" },
                { "progress": "[導入][3/5][3/55]", "speaker": "", "dialogue": "話者なし" },
                { "progress": "[導入][4/5][4/55]", "speaker": "MALE", "dialogue": "やあ!" }
              ]
            }
            """;

        var result = AiContentResponseParse.ParsePodcastDialogue(json, timestamp);

        Assert.Equal(2, result.Count);
        Assert.Equal(new DialogueEntry(Speaker.Female, "こんにちは", 0, timestamp), result[0]);
        Assert.Equal(new DialogueEntry(Speaker.Male, "やあ！", 1, timestamp), result[1]);
    }

    [Fact]
    public void ParsePodcastDialogue_DoesNotCorruptJsonWithoutInnerBrackets_AndCleansEachDialogue()
    {
        var timestamp = new DateTime(2026, 6, 1, 15, 0, 0);
        const string fencedWithoutProgress = """
            ```json
            {
              "dialogues": [
                { "speaker": "Female", "dialogue": "１００円[1]ですか?" },
                { "speaker": "Male", "dialogue": "[出典のみ]" },
                { "speaker": "Male", "dialogue": "12:30 (01:23) そうですね!" }
              ]
            }
            ```
            """;

        var result = AiContentResponseParse.ParsePodcastDialogue(fencedWithoutProgress, timestamp);

        Assert.Equal(2, result.Count);
        Assert.Equal(new DialogueEntry(Speaker.Female, "100円ですか？", 0, timestamp), result[0]);
        Assert.Equal(new DialogueEntry(Speaker.Male, "12:30  そうですね！", 1, timestamp), result[1]);
    }

    [Fact]
    public void ParsePodcastDialogue_ReturnsEmpty_WhenBlankOrNoDialogues()
    {
        Assert.Empty(AiContentResponseParse.ParsePodcastDialogue(""));
        Assert.Empty(AiContentResponseParse.ParsePodcastDialogue("   "));
        Assert.Empty(AiContentResponseParse.ParsePodcastDialogue("{}"));
    }

    [Fact]
    public void ParsePodcastDialogue_ThrowsFormatException_OnInvalidJsonOrUnknownSpeaker()
    {
        Assert.Throws<FormatException>(() => AiContentResponseParse.ParsePodcastDialogue("{invalid"));
        Assert.Throws<FormatException>(() => AiContentResponseParse.ParsePodcastDialogue(
            """{"dialogues":[{"speaker":"Robot","dialogue":"beep"}]}"""));
    }

    [Fact]
    public void ConvertPodcastJsonToText_UnwrapsCodeBlockWithoutProgressFieldAndFormatsReadableText()
    {
        const string fenced = """
            ```json
            {
              "dialogues": [
                { "speaker": "Female", "dialogue": "最初の発言[1]?" },
                { "speaker": "Male", "dialogue": "次の発言!" }
              ]
            }
            ```
            """;

        var text = AiContentResponseParse.ConvertPodcastJsonToText(fenced);
        var expected = $"{SpeakerName.GetDisplayName(Speaker.Female)}: 最初の発言？{Environment.NewLine}{Environment.NewLine}{SpeakerName.GetDisplayName(Speaker.Male)}: 次の発言！";
        Assert.Equal(expected, text);
    }

    [Fact]
    public void ParseTaskOutput_AppliesTextCleaningForProse_AndPreservesJsonForPodcast()
    {
        var timestamp = new DateTime(2026, 6, 1, 15, 0, 0);

        var summary = AiContentResponseParse.ParseTaskOutput(
            TaskType.Summary,
            "```markdown\n要約[1]?\n```");
        Assert.Equal("要約？", summary.NormalizedText);
        Assert.Null(summary.PodcastDialogues);

        var podcast = AiContentResponseParse.ParseTaskOutput(
            TaskType.Podcast,
            """
            ```json
            {"dialogues":[{"speaker":"Female","dialogue":"こんにちは[1]!"}]}
            ```
            """,
            timestamp);

        Assert.Equal("""{"dialogues":[{"speaker":"Female","dialogue":"こんにちは[1]!"}]}""", podcast.NormalizedText);
        Assert.NotNull(podcast.PodcastDialogues);
        var entry = Assert.Single(podcast.PodcastDialogues!);
        Assert.Equal(new DialogueEntry(Speaker.Female, "こんにちは！", 0, timestamp), entry);
    }
}
