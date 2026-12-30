using System.Text.Json;

namespace AiTools.Tests.Utilities;

public class CoreExtensionsTests
{
    private sealed record SamplePayload(string UserName, int RetryCount);

    [Fact]
    public void DateTimeExtensions_FormatsAllDateTimeVariantsDeterministically()
    {
        // 2026-04-05 は日曜日
        var dt = new DateTime(2026, 4, 5, 9, 7, 3, 45);

        Assert.Equal("2026年04月05日 09:07", dt.ToDisplayString());
        Assert.Equal("2026/04/05 09:07", dt.ToDisplayShortString());
        Assert.Equal("2026/04/05(日)", dt.ToPromptString());
        Assert.Equal("2026/04/05(日) 9時", dt.ToPromptPodcastString());
        Assert.Equal("2026/04/05", dt.ToPromptShortString());
        Assert.Equal("20260405090703", dt.ToFileNameString());
        Assert.Equal("2026-04-05 09:07:03.045", dt.ToLogString());
    }

    [Fact]
    public void HttpRequestExtensions_AddGoogleApiKey_AddsHeaderOnlyWhenNonWhitespace()
    {
        using var reqWithKey = new HttpRequestMessage(HttpMethod.Get, "https://example.com")
            .AddGoogleApiKey("my-api-key");
        Assert.Equal("my-api-key", reqWithKey.Headers.GetValues(HttpHeaderKeys.XGoogApiKey).Single());

        using var reqBlank = new HttpRequestMessage(HttpMethod.Get, "https://example.com")
            .AddGoogleApiKey("   ");
        Assert.False(reqBlank.Headers.Contains(HttpHeaderKeys.XGoogApiKey));
    }

    [Fact]
    public void HttpRequestExtensions_AddOpenRouterHeaders_SetsAppHeadersAndOptionalBearerAuth()
    {
        using var reqWithKey = new HttpRequestMessage(HttpMethod.Post, "https://openrouter.ai/api/v1/chat")
            .AddOpenRouterHeaders("or-key-123");

        Assert.Equal("Bearer", reqWithKey.Headers.Authorization?.Scheme);
        Assert.Equal("or-key-123", reqWithKey.Headers.Authorization?.Parameter);
        Assert.Equal("AiTools", reqWithKey.Headers.GetValues("X-OpenRouter-Title").Single());
        Assert.Equal("https://aitools.local", reqWithKey.Headers.GetValues("HTTP-Referer").Single());

        using var reqWithoutKey = new HttpRequestMessage(HttpMethod.Get, "https://openrouter.ai/api/v1/models")
            .AddOpenRouterHeaders();

        Assert.Null(reqWithoutKey.Headers.Authorization);
        Assert.Equal("AiTools", reqWithoutKey.Headers.GetValues("X-OpenRouter-Title").Single());
    }

    [Fact]
    public async Task HttpRequestExtensions_WithJsonContent_SerializesUsingApiCamelCaseByDefault()
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "https://example.com")
            .WithJsonContent(new SamplePayload("Alice", 3));

        Assert.NotNull(req.Content);
        Assert.Equal("application/json", req.Content!.Headers.ContentType?.MediaType);

        var json = await req.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("Alice", doc.RootElement.GetProperty("userName").GetString());
        Assert.Equal(3, doc.RootElement.GetProperty("retryCount").GetInt32());
    }

    [Fact]
    public void HttpRequestExtensions_WithStreamingHeaders_ConfiguresSseHeaders()
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "https://example.com");
        req.Headers.Accept.ParseAdd("application/json");
        req.Headers.AcceptEncoding.ParseAdd("gzip");

        req.WithStreamingHeaders();

        Assert.Equal("text/event-stream", Assert.Single(req.Headers.Accept).MediaType);
        Assert.Equal("identity", Assert.Single(req.Headers.AcceptEncoding).Value);
        Assert.True(req.Headers.CacheControl?.NoCache);
    }

    [Theory]
    [InlineData(TaskType.Summary, 1.25)]
    [InlineData(TaskType.SummaryAudio, 1.25)]
    [InlineData(TaskType.Podcast, 1.5)]
    [InlineData(TaskType.PodcastAudio, 1.5)]
    [InlineData(TaskType.CommentAnalysisAudio, 1.0)]
    [InlineData(null, 1.0)]
    public void ContentTaskExtensions_GetPlaybackRate_ResolvesTextAndAudioTaskTypes(TaskType? taskType, double expectedRate)
    {
        var tasks = new List<ContentTaskSetting>
        {
            new() { TaskType = TaskType.Summary, PlaybackRate = 1.25 },
            new() { TaskType = TaskType.Podcast, PlaybackRate = 1.5 }
        };

        Assert.Equal(expectedRate, tasks.GetPlaybackRate(taskType));
    }
}
