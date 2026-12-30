namespace AiTools.Tests.Utilities;

public class SseStreamHelperTests
{
    private static MemoryStream CreateUtf8Stream(string content) =>
        new(Encoding.UTF8.GetBytes(content));

    private static async Task<List<string>> ReadAllAsync(string content, string providerName = "TestProvider", CancellationToken token = default)
    {
        using var stream = CreateUtf8Stream(content);
        var results = new List<string>();
        await foreach (var line in SseStreamHelper.ReadJsonLinesAsync(stream, providerName, token))
        {
            results.Add(line);
        }
        return results;
    }

    [Fact]
    public async Task ReadJsonLinesAsync_ParsesStandardMultiLineCommentsAndDoneMarker()
    {
        const string sse = """
            : keep-alive comment

            data: {"index":1}

            DATA: {"index":2,
            data: "text":"multi-line"}

            data:

            data: [DONE]

            data: {"index":3}
            """;

        var items = await ReadAllAsync(sse, token: TestContext.Current.CancellationToken);

        Assert.Equal(2, items.Count);
        Assert.Equal("""{"index":1}""", items[0]);
        Assert.Equal("{\"index\":2,\n\"text\":\"multi-line\"}", items[1]);
    }

    [Fact]
    public async Task ReadJsonLinesAsync_StopsOnCaseInsensitiveDoneMarker()
    {
        const string sse = "data: {\"a\":1}\n\ndata: [done]\n\ndata: {\"a\":2}\n\n";

        var items = await ReadAllAsync(sse, token: TestContext.Current.CancellationToken);

        Assert.Single(items);
        Assert.Equal("""{"a":1}""", items[0]);
    }

    [Fact]
    public async Task ReadJsonLinesAsync_FlushesTrailingEventWithoutBlankLine_AndIgnoresTrailingDone()
    {
        var itemsWithTrailingData = await ReadAllAsync(
            "data: {\"a\":1}\n\ndata: {\"a\":2}",
            token: TestContext.Current.CancellationToken);

        Assert.Equal(["""{"a":1}""", """{"a":2}"""], itemsWithTrailingData);

        var itemsWithTrailingDone = await ReadAllAsync(
            "data: {\"a\":1}\n\ndata: [DONE]",
            token: TestContext.Current.CancellationToken);

        Assert.Equal(["""{"a":1}"""], itemsWithTrailingDone);
    }

    [Fact]
    public async Task ReadJsonLinesAsync_SupportsRawJsonFallback_OnlyWhenBufferIsEmpty()
    {
        const string rawStream = """
            {"raw":1}
            data: {"buffered":true}
            {"ignoredWhileBuffering":true}

            {"raw":2}
            """;

        var items = await ReadAllAsync(rawStream, token: TestContext.Current.CancellationToken);

        Assert.Equal(
            ["""{"raw":1}""", """{"buffered":true}""", """{"raw":2}"""],
            items);
    }

    [Fact]
    public async Task ReadJsonLinesAsync_ThrowsOperationCanceledException_WhenCancelled()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ReadAllAsync("data: {\"a\":1}\n\n", token: cts.Token));
    }

    [Fact]
    public async Task ReadJsonLinesAsync_ThrowsHttpRequestException_WhenErrorChunkArrivesInStream()
    {
        const string sseWithError = """
            data: {"delta":{"text":"ok"}}

            data: {"error":{"code":429,"message":"Too many requests","status":"RESOURCE_EXHAUSTED"}}

            """;

        using var stream = CreateUtf8Stream(sseWithError);
        var received = new List<string>();

        var ex = await Assert.ThrowsAsync<HttpRequestException>(async () =>
        {
            await foreach (var line in SseStreamHelper.ReadJsonLinesAsync(stream, "Gemini", TestContext.Current.CancellationToken))
            {
                received.Add(line);
            }
        });

        Assert.Single(received);
        Assert.Equal(HttpStatusCode.TooManyRequests, ex.StatusCode);
        Assert.Contains("Gemini", ex.Message);
        Assert.Contains("Too many requests", ex.Message);
    }

    [Fact]
    public async Task ReadJsonLinesAsync_ThrowsHttpRequestException_WhenTrailingOrRawFallbackChunkHasError()
    {
        var trailingEx = await Assert.ThrowsAsync<HttpRequestException>(() =>
            ReadAllAsync("""data: {"error":{"code":"server_error","message":"backend down"}}""", "OpenRouter", TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, trailingEx.StatusCode);
        Assert.Contains("OpenRouter", trailingEx.Message);

        var rawEx = await Assert.ThrowsAsync<HttpRequestException>(() =>
            ReadAllAsync("""{"error":{"code":503,"message":"overloaded"}}""", "Gemini", TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, rawEx.StatusCode);
        Assert.Contains("overloaded", rawEx.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("""{"delta":{"text":"normal"}}""")]
    [InlineData("""{"delta":{"text":"contains \"error\" in value"}}""")]
    [InlineData("""{"error_count":0}""")]
    [InlineData("""{"errors":[]}""")]
    [InlineData("""{"interaction":{"errors":[]}}""")]
    [InlineData("""{"error": invalid-json""")]
    public void CheckAndThrowIfError_DoesNotThrow_ForNonErrorOrInvalidJson(string? json)
    {
        var ex = Record.Exception(() => SseStreamHelper.CheckAndThrowIfError(json, "TestProvider"));
        Assert.Null(ex);
    }

    [Theory]
    [InlineData("""{"error":{"message":"root error","code":400}}""", "root error", HttpStatusCode.BadRequest)]
    [InlineData("""{"error":{"message":"str code","code":"503"}}""", "str code", HttpStatusCode.ServiceUnavailable)]
    [InlineData("""{"error":{"message":"unavailable","status":"UNAVAILABLE"}}""", "unavailable", HttpStatusCode.ServiceUnavailable)]
    [InlineData("""{"error":{"message":"server fail","code":"server_error"}}""", "server fail", HttpStatusCode.ServiceUnavailable)]
    [InlineData("""{"error":{"message":"quota","status":"RESOURCE_EXHAUSTED"}}""", "quota", HttpStatusCode.TooManyRequests)]
    [InlineData("""{"error":{"message":"rate limit","code":"rate_limit_exceeded"}}""", "rate limit", HttpStatusCode.TooManyRequests)]
    [InlineData("""{"interaction":{"error":{"message":"nested error","code":500}}}""", "nested error", HttpStatusCode.InternalServerError)]
    [InlineData("""{"interaction":{"errors":[{"message":"nested errors array","status":"UNAVAILABLE"}]}}""", "nested errors array", HttpStatusCode.ServiceUnavailable)]
    [InlineData("""{"errors":[{"message":"root errors array","code":429}]}""", "root errors array", HttpStatusCode.TooManyRequests)]
    public void CheckAndThrowIfError_DetectsAllSupportedErrorShapesAndResolvesHttpStatus(
        string json,
        string expectedMessagePart,
        HttpStatusCode expectedStatus)
    {
        var ex = Assert.Throws<HttpRequestException>(() => SseStreamHelper.CheckAndThrowIfError(json, "ProviderA"));

        Assert.Equal(expectedStatus, ex.StatusCode);
        Assert.Contains("ProviderA", ex.Message);
        Assert.Contains(expectedMessagePart, ex.Message);
    }

    [Fact]
    public void CheckAndThrowIfError_HandlesStringErrorValueAndFallbackMessagesAndUnknownStatusCode()
    {
        var stringValEx = Assert.Throws<HttpRequestException>(() =>
            SseStreamHelper.CheckAndThrowIfError("""{"error":"plain error text"}""", "P1"));
        Assert.Null(stringValEx.StatusCode);
        Assert.Contains("plain error text", stringValEx.Message);

        var statusFallbackEx = Assert.Throws<HttpRequestException>(() =>
            SseStreamHelper.CheckAndThrowIfError("""{"error":{"status":"RESOURCE_EXHAUSTED"}}""", "P2"));
        Assert.Equal(HttpStatusCode.TooManyRequests, statusFallbackEx.StatusCode);
        Assert.Contains("RESOURCE_EXHAUSTED", statusFallbackEx.Message);

        var defaultMessageEx = Assert.Throws<HttpRequestException>(() =>
            SseStreamHelper.CheckAndThrowIfError("""{"error":{"code":999}}""", "P3"));
        Assert.Null(defaultMessageEx.StatusCode);
        Assert.Contains("ストリーム処理中にエラーが発生しました。", defaultMessageEx.Message);
    }
}
