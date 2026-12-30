namespace AiTools.Tests.Utilities;

public class HistoryMappingAndHelpersTests
{
    [Fact]
    public void MultiSpeakerTextParser_ParsesHalfAndFullWidthColonsAndSkipsInvalidLines()
    {
        const string input = """
            Alice: こんにちは
            区切りなし行
            : 話者名なし
            Bob：やあ、元気？
            Alice：元気だよ
            Charlie: 3人目もMale側
            """;

        var items = MultiSpeakerTextParser.Parse(input);

        Assert.Equal(4, items.Count);
        Assert.Equal(new TextItem(Speaker.Female, "こんにちは"), items[0]);
        Assert.Equal(new TextItem(Speaker.Male, "やあ、元気？"), items[1]);
        Assert.Equal(new TextItem(Speaker.Female, "元気だよ"), items[2]);
        Assert.Equal(new TextItem(Speaker.Male, "3人目もMale側"), items[3]);
    }

    [Fact]
    public void DisplayHelpers_FormatModelProviderAndPodcastText()
    {
        Assert.Equal(string.Empty, DisplayModelHelper.GetCleanModelName(null));
        Assert.Equal(string.Empty, DisplayModelHelper.GetCleanModelName("   "));
        Assert.Equal("gemini-2.5-flash", DisplayModelHelper.GetCleanModelName("google/gemini-2.5-flash"));
        Assert.Equal("plain-model", DisplayModelHelper.GetCleanModelName("plain-model"));
        Assert.Equal("trailing/", DisplayModelHelper.GetCleanModelName("trailing/"));

        Assert.Equal("不明", DisplayProviderHelper.GetProviderDisplayName(null));
        Assert.Equal(SupportedProviders.GetDisplayName(AiProviderType.Gemini), DisplayProviderHelper.GetProviderDisplayName(AiProviderType.Gemini));

        Assert.Equal("********", DisplayTextHelper.MaskSecret(null));
        Assert.Equal("********", DisplayTextHelper.MaskSecret("   "));
        Assert.Equal("********", DisplayTextHelper.MaskSecret("1234567"));
        Assert.Equal("...5678", DisplayTextHelper.MaskSecret("12345678"));
    }

    [Fact]
    public void RequestAndCommentValidationExtensions_ValidateProperly()
    {
        var validText = new TextGenerationRequest
        {
            ModelName = "m1",
            ChatHistory = [new ChatTurn(ChatRole.User, "hi")]
        };
        validText.EnsureValid();

        Assert.Throws<InvalidOperationException>(() =>
            new TextGenerationRequest { ModelName = "m1", ChatHistory = [] }.EnsureValid());
        Assert.Throws<InvalidOperationException>(() =>
            new TextGenerationRequest { ModelName = "m1", ChatHistory = [new ChatTurn(ChatRole.User, "  ")] }.EnsureValid());
        Assert.Throws<InvalidOperationException>(() =>
            new TextGenerationRequest { ModelName = "", ChatHistory = [new ChatTurn(ChatRole.User, "hi")] }.EnsureValid());

        var validTts = new TtsGenerationRequest { TextItems = [new TextItem(Speaker.Main, "hello")] };
        validTts.EnsureValid();
        Assert.Throws<InvalidOperationException>(() => new TtsGenerationRequest { TextItems = [] }.EnsureValid());
        Assert.Throws<InvalidOperationException>(() =>
            new TtsGenerationRequest { TextItems = [new TextItem(Speaker.Main, " ")] }.EnsureValid());

        Assert.Throws<InvalidOperationException>(() =>
            new SttGenerationRequest { FilePath = "non-existent-file-xyz.mp3", MimeType = "audio/mp3" }.EnsureValid());

        List<CommentData> comments = Enumerable.Range(1, CommentValidationExtensions.MinimumRequiredCommentCount)
            .Select(i => new CommentData($"c{i}"))
            .ToList();
        comments.EnsureSufficientComments();

        Assert.Throws<InvalidOperationException>(() => ((List<CommentData>?)null).EnsureSufficientComments());
        Assert.Throws<InvalidOperationException>(() => new List<CommentData> { new("only 1") }.EnsureSufficientComments());
        Assert.Throws<InvalidOperationException>(() => comments.EnsureSufficientComments(requiredCount: 5, maxCount: 2));

        var formatted = new[]
        {
            new InteractionAnnotation { Speaker = "spk:0", Text = "こんにちは" },
            new InteractionAnnotation { Speaker = "spk:1", Text = "こんばんは" }
        }.FormatTranscript();
        Assert.Contains("話者1", formatted);
        Assert.Contains("話者2", formatted);
    }
}
