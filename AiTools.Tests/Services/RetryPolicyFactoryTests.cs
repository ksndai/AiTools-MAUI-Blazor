namespace AiTools.Tests.Services;

public class RetryPolicyFactoryTests
{
    private sealed class FakeRetrySettingsProvider(int retryCount, double retryDelaySeconds) : IRetrySettingsProvider
    {
        public int RetryCount { get; set; } = retryCount;
        public double RetryDelaySeconds { get; set; } = retryDelaySeconds;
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
    public async Task CreatePolicy_RetriesOnTransientHttpStatusCodes_AndSucceeds(HttpStatusCode statusCode)
    {
        var factory = new RetryPolicyFactory(
            new FakeRetrySettingsProvider(retryCount: 2, retryDelaySeconds: 0.01),
            NullLogger<RetryPolicyFactory>.Instance)
        {
            JitterProvider = static () => 0.0
        };

        int attempts = 0;
        var messages = new List<string>();
        var context = new Context
        {
            [RetryPolicyFactory.ContextKey_Request] = new FakeRetryableRequest("テスト処理", messages),
            [RetryPolicyFactory.ContextKey_Token] = CancellationToken.None
        };

        var result = await factory.CreatePolicy().ExecuteAsync(async (_, _) =>
        {
            attempts++;
            await Task.Yield();
            if (attempts < 3)
            {
                throw new HttpRequestException("transient", null, statusCode);
            }
            return "ok";
        }, context, CancellationToken.None);

        Assert.Equal("ok", result);
        Assert.Equal(3, attempts);
        Assert.Contains(messages, m => m.Contains($"HTTP {(int)statusCode}"));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task CreatePolicy_DoesNotRetryOnPermanent4xxErrors(HttpStatusCode statusCode)
    {
        var factory = new RetryPolicyFactory(
            new FakeRetrySettingsProvider(retryCount: 3, retryDelaySeconds: 0.01),
            NullLogger<RetryPolicyFactory>.Instance)
        {
            JitterProvider = static () => 0.0
        };

        int attempts = 0;

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            factory.CreatePolicy().ExecuteAsync(() =>
            {
                attempts++;
                throw new HttpRequestException("permanent", null, statusCode);
            }));

        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task CreatePolicy_RetriesOnTransientExternalApiException_AndReportsErrorReason()
    {
        var factory = new RetryPolicyFactory(
            new FakeRetrySettingsProvider(retryCount: 1, retryDelaySeconds: 0.01),
            NullLogger<RetryPolicyFactory>.Instance)
        {
            JitterProvider = static () => 0.0
        };

        int attempts = 0;
        var messages = new List<string>();
        var context = new Context
        {
            [RetryPolicyFactory.ContextKey_Request] = new FakeRetryableRequest("TTS生成", messages),
            [RetryPolicyFactory.ContextKey_Token] = CancellationToken.None
        };

        await factory.CreatePolicy().ExecuteAsync((_, _) =>
        {
            attempts++;
            if (attempts == 1)
            {
                throw new TransientExternalApiException("unavailable", errorReason: "gRPC Unavailable");
            }
            return Task.CompletedTask;
        }, context, CancellationToken.None);

        Assert.Equal(2, attempts);
        Assert.Contains(messages, m => m.Contains("gRPC Unavailable"));
    }

    [Fact]
    public async Task CreatePolicy_DoesNotRetryWhenCancelledByUser()
    {
        var factory = new RetryPolicyFactory(
            new FakeRetrySettingsProvider(retryCount: 3, retryDelaySeconds: 0.01),
            NullLogger<RetryPolicyFactory>.Instance);

        using var cts = new CancellationTokenSource();
        int attempts = 0;
        var context = new Context
        {
            [RetryPolicyFactory.ContextKey_Token] = cts.Token
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            factory.CreatePolicy().ExecuteAsync((_, token) =>
            {
                attempts++;
                cts.Cancel();
                token.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            }, context, cts.Token));

        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task EnsureSuccessStatusCodeWithDetailAsync_ExtractsRetryAfterHeader_AndPrioritizesOverBackoff()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
            Content = new StringContent("rate limited", Encoding.UTF8, "text/plain")
        };
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(7));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() =>
            response.EnsureSuccessStatusCodeWithDetailAsync("TestAPI", TestContext.Current.CancellationToken));

        Assert.Equal(TimeSpan.FromSeconds(7), ex.Data[HttpResponseExtensions.RetryAfterDataKey]);

        var factory = new RetryPolicyFactory(
            new FakeRetrySettingsProvider(retryCount: 2, retryDelaySeconds: 30),
            NullLogger<RetryPolicyFactory>.Instance)
        {
            JitterProvider = static () => 0.5
        };

        // Retry-After (7s) は指数バックオフ (30.5s) より短くても優先して採用される
        var waitDuration = factory.CalculateWaitDuration(ex, retryCount: 1);
        Assert.Equal(TimeSpan.FromSeconds(7), waitDuration);
    }

    [Fact]
    public async Task EnsureSuccessStatusCodeWithDetailAsync_ExtractsRetryInfoDelayJson_AndClampsAt120Seconds()
    {
        const string retryInfo429Body = """
            {
              "error": {
                "code": 429,
                "message": "Quota exceeded",
                "status": "RESOURCE_EXHAUSTED",
                "details": [
                  {
                    "@type": "type.googleapis.com/google.rpc.RetryInfo",
                    "retryDelay": "34.4s"
                  }
                ]
              }
            }
            """;

        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
            Content = new StringContent(retryInfo429Body, Encoding.UTF8, "application/json")
        };

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() =>
            response.EnsureSuccessStatusCodeWithDetailAsync("Gemini", TestContext.Current.CancellationToken));

        Assert.Equal(TimeSpan.FromSeconds(34.4), ex.Data[HttpResponseExtensions.RetryAfterDataKey]);

        // 上限 120 秒クランプの検証（配列ラップ形式も含む）
        const string excessiveDelayBody = """
            [
              {
                "error": {
                  "code": 429,
                  "details": [
                    {
                      "@type": "type.googleapis.com/google.rpc.RetryInfo",
                      "retryDelay": "300s"
                    }
                  ]
                }
              }
            ]
            """;

        using var clampedResponse = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
            Content = new StringContent(excessiveDelayBody, Encoding.UTF8, "application/json")
        };

        var clampedEx = await Assert.ThrowsAsync<HttpRequestException>(() =>
            clampedResponse.EnsureSuccessStatusCodeWithDetailAsync("Gemini", TestContext.Current.CancellationToken));

        Assert.Equal(TimeSpan.FromSeconds(120), clampedEx.Data[HttpResponseExtensions.RetryAfterDataKey]);
    }

    [Fact]
    public async Task EnsureSuccessStatusCodeWithDetailAsync_SkipsNonStringRetryInfoFieldsAndExtractsValidEntry()
    {
        const string mixedDetailsBody = """
            {
              "error": {
                "code": 429,
                "details": [
                  {
                    "@type": 12345,
                    "retryDelay": "99s"
                  },
                  {
                    "@type": "type.googleapis.com/google.rpc.RetryInfo",
                    "retryDelay": { "seconds": 10 }
                  },
                  {
                    "@type": "type.googleapis.com/google.rpc.RetryInfo",
                    "retryDelay": "15.5s"
                  }
                ]
              }
            }
            """;

        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
            Content = new StringContent(mixedDetailsBody, Encoding.UTF8, "application/json")
        };

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() =>
            response.EnsureSuccessStatusCodeWithDetailAsync("Gemini", TestContext.Current.CancellationToken));

        Assert.Equal(TimeSpan.FromSeconds(15.5), ex.Data[HttpResponseExtensions.RetryAfterDataKey]);
    }

    [Theory]
    [InlineData("NaNs")]
    [InlineData("Infinitys")]
    [InlineData("-Infinitys")]
    public async Task EnsureSuccessStatusCodeWithDetailAsync_IgnoresNonFiniteRetryInfoDelay(string invalidDelay)
    {
        string body = $$"""
            {
              "error": {
                "code": 429,
                "details": [
                  {
                    "@type": "type.googleapis.com/google.rpc.RetryInfo",
                    "retryDelay": "{{invalidDelay}}"
                  }
                ]
              }
            }
            """;

        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() =>
            response.EnsureSuccessStatusCodeWithDetailAsync("Gemini", TestContext.Current.CancellationToken));

        Assert.False(ex.Data.Contains(HttpResponseExtensions.RetryAfterDataKey));
    }

    [Theory]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    public async Task EnsureSuccessStatusCodeWithDetailAsync_IgnoresNonFiniteRawRetryAfterHeader(string rawHeader)
    {
        using var response = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
        {
            Content = new StringContent("unavailable", Encoding.UTF8, "text/plain")
        };
        response.Headers.TryAddWithoutValidation("Retry-After", rawHeader);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() =>
            response.EnsureSuccessStatusCodeWithDetailAsync("TestAPI", TestContext.Current.CancellationToken));

        Assert.False(ex.Data.Contains(HttpResponseExtensions.RetryAfterDataKey));
    }

    [Theory]
    [InlineData("1e300")]
    [InlineData("999999999999999")]
    public async Task EnsureSuccessStatusCodeWithDetailAsync_ClampsHugeFiniteRawRetryAfterHeaderWithoutOverflow(string rawHeader)
    {
        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
            Content = new StringContent("rate limited", Encoding.UTF8, "text/plain")
        };
        response.Headers.TryAddWithoutValidation("Retry-After", rawHeader);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() =>
            response.EnsureSuccessStatusCodeWithDetailAsync("TestAPI", TestContext.Current.CancellationToken));

        Assert.Equal(TimeSpan.FromSeconds(120), ex.Data[HttpResponseExtensions.RetryAfterDataKey]);
    }

    [Theory]
    [InlineData("1e300s")]
    [InlineData("999999999999999s")]
    public async Task EnsureSuccessStatusCodeWithDetailAsync_ClampsHugeFiniteRetryInfoDelayWithoutOverflow(string hugeDelay)
    {
        string body = $$"""
            {
              "error": {
                "code": 429,
                "details": [
                  {
                    "@type": "type.googleapis.com/google.rpc.RetryInfo",
                    "retryDelay": "{{hugeDelay}}"
                  }
                ]
              }
            }
            """;

        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() =>
            response.EnsureSuccessStatusCodeWithDetailAsync("Gemini", TestContext.Current.CancellationToken));

        Assert.Equal(TimeSpan.FromSeconds(120), ex.Data[HttpResponseExtensions.RetryAfterDataKey]);
    }

    [Fact]
    public async Task CreatePolicy_CapturesMaxRetryCountAtCreation()
    {
        var settings = new FakeRetrySettingsProvider(retryCount: 2, retryDelaySeconds: 0.01);
        var factory = new RetryPolicyFactory(settings, NullLogger<RetryPolicyFactory>.Instance)
        {
            JitterProvider = static () => 0.0
        };

        int attempts = 0;
        var messages = new List<string>();
        var context = new Context
        {
            [RetryPolicyFactory.ContextKey_Request] = new FakeRetryableRequest("設定変更テスト", messages),
            [RetryPolicyFactory.ContextKey_Token] = CancellationToken.None
        };

        var policy = factory.CreatePolicy();
        // ポリシー生成後に設定を変更しても、進捗通知の分母は生成時の 2 のまま維持される
        settings.RetryCount = 1;

        await policy.ExecuteAsync((_, _) =>
        {
            attempts++;
            if (attempts < 3)
            {
                throw new HttpRequestException("transient", null, HttpStatusCode.ServiceUnavailable);
            }
            return Task.CompletedTask;
        }, context, CancellationToken.None);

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
        var factory = new RetryPolicyFactory(
            new FakeRetrySettingsProvider(retryCount: 3, retryDelaySeconds: 10),
            NullLogger<RetryPolicyFactory>.Instance)
        {
            JitterProvider = () => jitterSeconds
        };

        var ex = new HttpRequestException("server error", null, HttpStatusCode.ServiceUnavailable);

        var actual = factory.CalculateWaitDuration(ex, retryCount);

        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), actual);
    }

    [Fact]
    public async Task CreatePolicy_WhenRetryCountIsZero_DoesNotRetry()
    {
        var factory = new RetryPolicyFactory(
            new FakeRetrySettingsProvider(retryCount: 0, retryDelaySeconds: 1),
            NullLogger<RetryPolicyFactory>.Instance);

        int attempts = 0;

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            factory.CreatePolicy().ExecuteAsync(() =>
            {
                attempts++;
                throw new HttpRequestException("error", null, HttpStatusCode.ServiceUnavailable);
            }));

        Assert.Equal(1, attempts);
    }
}
