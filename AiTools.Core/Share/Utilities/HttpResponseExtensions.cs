namespace AiTools.Core.Share.Utilities;

/// <summary>
/// HTTPレスポンスの拡張機能
/// </summary>
public static class HttpResponseExtensions
{
    /// <summary>
    /// HttpRequestException.Data に Retry-After 待機時間を格納する際のキー
    /// </summary>
    public const string RetryAfterDataKey = "RetryAfter";

    /// <summary>
    /// Retry-After ヘッダーの最大適用待機時間（秒）
    /// </summary>
    private const double MaxRetryAfterSeconds = 120.0;

    /// <summary>
    /// 成功ステータスコードの検証と詳細な例外送出
    /// </summary>
    public static async Task EnsureSuccessStatusCodeWithDetailAsync(
        this HttpResponseMessage response,
        string serviceName = "HTTP Request",
        CancellationToken token = default)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        string errorBody;
        try
        {
            errorBody = await response.Content.ReadAsStringAsync(token);
        }
        catch
        {
            errorBody = "(レスポンスボディの読み込みに失敗)";
        }

        var ex = new HttpRequestException(
            $"{serviceName} エラー {(int)response.StatusCode} ({response.StatusCode}) : {errorBody}",
            null,
            response.StatusCode);

        // 429 / 503 の場合は Retry-After ヘッダー（なければ google.rpc.RetryInfo の retryDelay）を抽出して付与
        if (response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable &&
            (TryExtractRetryAfter(response.Headers, out var retryAfter) ||
             TryExtractRetryInfoDelay(errorBody, out retryAfter)))
        {
            ex.Data[RetryAfterDataKey] = retryAfter;
        }

        throw ex;
    }

    /// <summary>
    /// Retry-After ヘッダーから待機時間を抽出（上限クランプ付き）
    /// </summary>
    private static bool TryExtractRetryAfter(HttpResponseHeaders headers, out TimeSpan retryAfter)
    {
        retryAfter = TimeSpan.Zero;
        var header = headers.RetryAfter;

        TimeSpan? candidate = header?.Delta;
        if (candidate is null && header?.Date is { } date)
        {
            candidate = date - DateTimeOffset.UtcNow;
        }

        // 小数秒など標準パーサで解釈されない生の Retry-After ヘッダーにも対応
        if (candidate is null &&
            headers.TryGetValues("Retry-After", out var rawValues))
        {
            var raw = rawValues.FirstOrDefault()?.Trim();
            if (!string.IsNullOrEmpty(raw) &&
                double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds))
            {
                return TryClampRetryDelaySeconds(seconds, out retryAfter);
            }
        }

        return TryClampRetryDelay(candidate, out retryAfter);
    }

    /// <summary>
    /// Google RPC 形式のエラーレスポンス JSON (google.rpc.RetryInfo.retryDelay) から待機時間を抽出
    /// </summary>
    private static bool TryExtractRetryInfoDelay(string? errorBody, out TimeSpan retryAfter)
    {
        retryAfter = TimeSpan.Zero;
        if (string.IsNullOrWhiteSpace(errorBody) ||
            !errorBody.Contains("retryDelay", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        try
        {
            var root = JsonNode.Parse(errorBody);
            var errorObj = root switch
            {
                JsonObject obj => obj["error"] as JsonObject ?? obj,
                JsonArray { Count: > 0 } arr => (arr[0] as JsonObject)?["error"] as JsonObject ?? arr[0] as JsonObject,
                _ => null
            };

            if (errorObj?["details"] is not JsonArray details)
            {
                return false;
            }

            foreach (var detail in details)
            {
                if (detail is not JsonObject detailObj)
                {
                    continue;
                }

                if (detailObj["@type"] is not JsonValue typeValue ||
                    !typeValue.TryGetValue<string>(out var typeStr) ||
                    string.IsNullOrEmpty(typeStr) ||
                    !typeStr.Contains("RetryInfo", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (detailObj["retryDelay"] is not JsonValue delayValue ||
                    !delayValue.TryGetValue<string>(out var rawDelayStr))
                {
                    continue;
                }

                var delayStr = rawDelayStr.Trim();
                if (!string.IsNullOrEmpty(delayStr) &&
                    delayStr.EndsWith('s') &&
                    double.TryParse(delayStr[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds))
                {
                    return TryClampRetryDelaySeconds(seconds, out retryAfter);
                }
            }
        }
        catch (Exception)
        {
            // JSON パース失敗時は元の HttpRequestException を優先してフォールバック
        }

        return false;
    }

    /// <summary>
    /// 秒数で抽出した待機時間を正の有限値かつ上限値以内にクランプ（TimeSpan.FromSeconds オーバーフロー防止）
    /// </summary>
    private static bool TryClampRetryDelaySeconds(double seconds, out TimeSpan retryAfter)
    {
        retryAfter = TimeSpan.Zero;
        if (!double.IsFinite(seconds) || seconds <= 0)
        {
            return false;
        }

        retryAfter = TimeSpan.FromSeconds(Math.Min(seconds, MaxRetryAfterSeconds));
        return true;
    }

    /// <summary>
    /// 抽出した待機時間を正の値かつ上限値以内にクランプ
    /// </summary>
    private static bool TryClampRetryDelay(TimeSpan? candidate, out TimeSpan retryAfter)
    {
        retryAfter = TimeSpan.Zero;
        if (candidate is not { } delay || delay <= TimeSpan.Zero)
        {
            return false;
        }

        var maxDelay = TimeSpan.FromSeconds(MaxRetryAfterSeconds);
        retryAfter = delay > maxDelay ? maxDelay : delay;
        return true;
    }
}
