namespace AiTools.Tests.Services;

public class PromptBuilderServiceTests
{
    private sealed class FakeAppSettingsProvider(AppSettings settings) : IAppSettingsProvider
    {
        public AppSettings GetCurrentSettings() => settings;
    }

    private sealed class FakePromptContext : IPromptContext
    {
        public string? Title { get; init; }
        public PromptContent? PromptContent { get; init; }
        public DateTime? ContentPublishedAt { get; init; }
        public List<CommentData>? Comments { get; init; }
        public string? YouTubeChannelName { get; init; }
        public string? Source { get; init; }
    }

    [Fact]
    public void FormatCommentsForPrompt_ReturnsPlaceholder_WhenNullOrNoValidComments()
    {
        var service = new PromptBuilderService(new FakeAppSettingsProvider(new AppSettings()));

        Assert.Equal("(コメントがありません。)", service.FormatCommentsForPrompt(null, applyLimits: true));
        Assert.Equal("(コメントがありません。)", service.FormatCommentsForPrompt([], applyLimits: false));
        Assert.Equal("(コメントがありません。)", service.FormatCommentsForPrompt([new CommentData("   ")], applyLimits: true));
    }

    [Fact]
    public void FormatCommentsForPrompt_FormatsMetadataHierarchyAndReplies()
    {
        var service = new PromptBuilderService(new FakeAppSettingsProvider(new AppSettings()));
        var comments = new List<CommentData>
        {
            new(
                Text: "1行目\n2行目",
                UserType: CommentUserType.Expert,
                AuthorName: "山田",
                AuthorTitle: "教授",
                PostedAt: new DateTime(2026, 4, 5),
                Replies:
                [
                    new CommentData("   "),
                    new CommentData(
                        Text: "返信です",
                        UserType: CommentUserType.Author,
                        PostedAt: new DateTime(2026, 4, 6))
                ])
        };

        var formatted = service.FormatCommentsForPrompt(comments, applyLimits: false);

        Assert.Contains("- [ID:1] [2026/04/05] [専門家:山田(教授)] 1行目 2行目", formatted);
        Assert.Contains("  - [ID:1-1] [返信] [2026/04/06] [動画投稿者本人] 返信です", formatted);
    }

    [Fact]
    public void FormatCommentsForPrompt_AppliesAndBypassesLimits()
    {
        var settings = new AppSettings
        {
            Generation = new GenerationSettings
            {
                MaxCommentCount = 1,
                MaxCommentLengthToAnalyze = 5
            }
        };
        var service = new PromptBuilderService(new FakeAppSettingsProvider(settings));
        var comments = new List<CommentData>
        {
            new("1234567890"),
            new("second comment")
        };

        var limited = service.FormatCommentsForPrompt(comments, applyLimits: true);
        Assert.Contains("[ID:1] 12345……", limited);
        Assert.DoesNotContain("[ID:2]", limited);

        var unlimited = service.FormatCommentsForPrompt(comments, applyLimits: false);
        Assert.Contains("[ID:1] 1234567890", unlimited);
        Assert.Contains("[ID:2] second comment", unlimited);
    }

    [Fact]
    public void GetPrompts_BuildsExpectedUserAndSystemPromptsPerTaskType()
    {
        var service = new PromptBuilderService(new FakeAppSettingsProvider(new AppSettings()));
        var context = new FakePromptContext
        {
            Source = "Yahoo!ニュース",
            YouTubeChannelName = "TestChannel",
            ContentPublishedAt = new DateTime(2026, 5, 1),
            Title = "サンプルタイトル",
            PromptContent = new PromptContent("  本文テキスト  ", "記事本文"),
            Comments = [new CommentData("コメント1")]
        };

        var (summarySystem, summaryUser) = service.GetPrompts(TaskType.Summary, context);
        Assert.Contains("ライター", summarySystem);
        Assert.Contains("- 情報源: Yahoo!ニュース", summaryUser);
        Assert.Contains("- チャンネル名: TestChannel", summaryUser);
        Assert.Contains("## タイトル", summaryUser);
        Assert.Contains("サンプルタイトル", summaryUser);
        Assert.Contains("## 記事本文", summaryUser);
        Assert.Contains("本文テキスト", summaryUser);
        Assert.DoesNotContain("## ネットのコメント", summaryUser);

        var (analysisSystem, analysisUser) = service.GetPrompts(TaskType.CommentAnalysis, context);
        Assert.Contains("コラムニスト", analysisSystem);
        Assert.Contains("## ネットのコメント", analysisUser);
        Assert.Contains("[ID:1] コメント1", analysisUser);

        var (podcastSystem, podcastUser) = service.GetPrompts(TaskType.Podcast, context);
        Assert.Contains("オーディオドラマの脚本家", podcastSystem);
        Assert.Contains($"合計{PodcastPromptBuilder.PodcastScriptConfig.Default.TotalLen}発言", podcastSystem);
        Assert.Contains("## ネットのコメント", podcastUser);

        Assert.Equal(string.Empty, service.GetPrompts(TaskType.Summary, null).User);
    }

    [Fact]
    public void GetPrompts_ThrowsArgumentException_ForUnsupportedTaskType()
    {
        var service = new PromptBuilderService(new FakeAppSettingsProvider(new AppSettings()));

        Assert.Throws<ArgumentException>(() => service.GetPrompts(TaskType.GetContent, null));
    }

    [Fact]
    public void GetPodcastSchema_HasExpectedStrictSchemaDefinition()
    {
        var service = new PromptBuilderService(new FakeAppSettingsProvider(new AppSettings()));
        var schema = service.GetPodcastSchema();

        Assert.Equal("object", schema.Type);
        Assert.False(schema.AdditionalProperties);
        Assert.Equal([JsonPodcastRoot.Keys.Dialogues], schema.Required);

        var dialoguesProp = schema.Properties![JsonPodcastRoot.Keys.Dialogues];
        Assert.Equal("array", dialoguesProp.Type);

        var itemSchema = dialoguesProp.Items!;
        Assert.Equal("object", itemSchema.Type);
        Assert.False(itemSchema.AdditionalProperties);
        Assert.Equal(
            [JsonDialogue.Keys.Progress, JsonDialogue.Keys.Speaker, JsonDialogue.Keys.Dialogue],
            itemSchema.Required);
        Assert.Equal(
            [nameof(Speaker.Female), nameof(Speaker.Male)],
            itemSchema.Properties![JsonDialogue.Keys.Speaker].Enum);
    }

    [Fact]
    public void PodcastScriptConfig_CreateRandomized_PreservesTotalLengthAndBounds()
    {
        var def = PodcastPromptBuilder.PodcastScriptConfig.Default;

        for (int i = 0; i < 50; i++)
        {
            var randomized = PodcastPromptBuilder.PodcastScriptConfig.CreateRandomized();
            Assert.Equal(def.TotalLen, randomized.TotalLen);
            Assert.InRange(randomized.IntroLen, def.IntroLen - 1, def.IntroLen + 1);
            Assert.InRange(randomized.StoryLen, def.StoryLen - 1, def.StoryLen + 1);
            Assert.InRange(randomized.SocialLen, def.SocialLen - 1, def.SocialLen + 1);
            Assert.InRange(randomized.PrivateLen, def.PrivateLen - 1, def.PrivateLen + 1);
            Assert.InRange(randomized.OutroLen, def.OutroLen - 1, def.OutroLen + 1);
        }
    }
}
