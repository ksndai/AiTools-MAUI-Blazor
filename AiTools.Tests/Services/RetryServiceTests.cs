namespace AiTools.Tests.Services;

public class RetryServiceTests
{
    private sealed class FakeAppSettingsProvider(int retryCount, int retryDelaySeconds) : IAppSettingsProvider
    {
        public AppSettings Settings { get; } = new()
        {
            Generation = new GenerationSettings
            {
                RetryCount = retryCount,
                RetryDelaySeconds = retryDelaySeconds
            }
        };

        public AppSettings GetCurrentSettings() => Settings;
    }

    private sealed class FakeRetryableRequest(string? processName, List<string> messages) : IRetryableRequest
    {
        public string? ProcessName { get; } = processName;
        public Func<string, Task>? ReportProgressAction { get; } = msg =>
        {
            messages.Add(msg);
            return Task.CompletedTask;
        };
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ExecuteAsync_RetriesOnTransientHttpStatusCodes_AndSucceeds(HttpStatusCode statusCode)
    {
        var retryService = new RetryService(
            new FakeAppSettingsProvider(retryCount: 2, retryDelaySeconds: 0))
        {
            JitterProvider = static () => 0.01
        };

        int attempts = 0;
        var messages = new List<string>();
        var request = new FakeRetryableRequest("テスト処理", messages);

        var result = await retryService.ExecuteAsync(async _ =>
        {
            attempts++;
            await Task.Yield();
            if (attempts < 3)
            {
                throw new HttpRequestException("transient", null, statusCode);
            }
            return "ok";
        }, request, TestContext.Current.CancellationToken);

        Assert.Equal("ok", result);
        Assert.Equal(3, attempts);
        Assert.Contains(messages, m => m.Contains($"HTTP {(int)statusCode}"));
        Assert.Contains(messages, m => m.Contains("再試行中... (1/2)"));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task ExecuteAsync_DoesNotRetryOnPermanent4xxErrors(HttpStatusCode statusCode)
    {
        var retryService = new RetryService(
            new FakeAppSettingsProvider(retryCount: 3, retryDelaySeconds: 0))
        {
            JitterProvider = static () => 0.0
        };

        int attempts = 0;

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            retryService.ExecuteAsync<string>(_ =>
            {
                attempts++;
                throw new HttpRequestException("permanent", null, statusCode);
            }, cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task ExecuteAsync_RetriesOnHttpTimeoutTaskCanceledException()
    {
        var retryService = new RetryService(
            new FakeAppSettingsProvider(retryCount: 1, retryDelaySeconds: 0))
        {
            JitterProvider = static () => 0.01
        };

        int attempts = 0;
        var messages = new List<string>();
        var request = new FakeRetryableRequest("タイムアウトテスト", messages);

        var result = await retryService.ExecuteAsync(_ =>
        {
            attempts++;
            if (attempts == 1)
            {
                throw new TaskCanceledException("timeout", new TimeoutException());
            }
            return Task.FromResult("ok");
        }, request, TestContext.Current.CancellationToken);

        Assert.Equal("ok", result);
        Assert.Equal(2, attempts);
        Assert.Contains(messages, m => m.Contains("タイムアウト（応答なし）"));
    }

    [Fact]
    public async Task ExecuteAsync_DoesNotRetryWhenCancelledByUser()
    {
        var retryService = new RetryService(
            new FakeAppSettingsProvider(retryCount: 3, retryDelaySeconds: 0));

        using var cts = new CancellationTokenSource();
        int attempts = 0;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            retryService.ExecuteAsync<bool>(token =>
            {
                attempts++;
                cts.Cancel();
                token.ThrowIfCancellationRequested();
                return Task.FromResult(true);
            }, cancellationToken: cts.Token));

        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task ExecuteAsync_CancelsImmediatelyDuringRetryDelay()
    {
        var retryService = new RetryService(
            new FakeAppSettingsProvider(retryCount: 2, retryDelaySeconds: 10))
        {
            JitterProvider = static () => 0.0
        };

        using var cts = new CancellationTokenSource();
        int attempts = 0;
        var request = new FakeRetryableRequest("待機キャンセルテスト", []);

        var task = retryService.ExecuteAsync<bool>(_ =>
        {
            attempts++;
            cts.CancelAfter(50);
            throw new HttpRequestException("transient", null, HttpStatusCode.ServiceUnavailable);
        }, request, cts.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task EnsureSuccessStatusCodeWithDetailAsync_ThrowsWithStatusCodeAndBody_OnErrorResponse()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
            Content = new StringContent("rate limited", Encoding.UTF8, "text/plain")
        };

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() =>
            response.EnsureSuccessStatusCodeWithDetailAsync("TestAPI", TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.TooManyRequests, ex.StatusCode);
        Assert.Contains("TestAPI", ex.Message);
        Assert.Contains("429", ex.Message);
        Assert.Contains("rate limited", ex.Message);
    }

    [Fact]
    public async Task EnsureSuccessStatusCodeWithDetailAsync_DoesNotThrow_OnSuccessResponse()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.OK);

        await response.EnsureSuccessStatusCodeWithDetailAsync("TestAPI", TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task ExecuteAsync_CapturesMaxRetryCountAtExecutionStart()
    {
        var settings = new FakeAppSettingsProvider(retryCount: 2, retryDelaySeconds: 0);
        var retryService = new RetryService(settings)
        {
            JitterProvider = static () => 0.01
        };

        int attempts = 0;
        var messages = new List<string>();
        var request = new FakeRetryableRequest("設定変更テスト", messages);

        await retryService.ExecuteAsync(_ =>
        {
            attempts++;
            // 実行開始後に設定を変更しても、進捗通知の分母は開始時の 2 のまま維持される
            settings.Settings.Generation.RetryCount = 1;
            if (attempts < 3)
            {
                throw new HttpRequestException("transient", null, HttpStatusCode.ServiceUnavailable);
            }
            return Task.FromResult(true);
        }, request, TestContext.Current.CancellationToken);

        Assert.Equal(3, attempts);
        Assert.Contains(messages, m => m.Contains("(2/2)"));
        Assert.DoesNotContain(messages, m => m.Contains("(2/1)"));
    }

    [Theory]
    [InlineData(1, 0.0, 10.0)]
    [InlineData(1, 0.5, 10.5)]
    [InlineData(2, 0.25, 20.25)]
    [InlineData(3, 0.999, 40.999)]
    public void CalculateWaitDuration_AppliesExponentialBackoffAndJitterDeterministically(
        int retryCount,
        double jitterSeconds,
        double expectedSeconds)
    {
        var retryService = new RetryService(
            new FakeAppSettingsProvider(retryCount: 3, retryDelaySeconds: 10))
        {
            JitterProvider = () => jitterSeconds
        };

        var actual = retryService.CalculateWaitDuration(retryCount);

        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), actual);
    }

    [Fact]
    public async Task ExecuteAsync_WhenRetryCountIsZero_DoesNotRetry()
    {
        var retryService = new RetryService(
            new FakeAppSettingsProvider(retryCount: 0, retryDelaySeconds: 1));

        int attempts = 0;

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            retryService.ExecuteAsync<bool>(_ =>
            {
                attempts++;
                throw new HttpRequestException("error", null, HttpStatusCode.ServiceUnavailable);
            }, cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(1, attempts);
    }
}
