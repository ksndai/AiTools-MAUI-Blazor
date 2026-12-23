namespace AiTools.Core.Services;

public interface IRetryPolicyFactory
{
    /// <summary>
    /// 共通のPollyリトライポリシーの生成
    /// </summary>
    AsyncPolicy CreatePolicy();
}

/// <summary>
/// 共通のPollyリトライポリシーを生成するファクトリクラス
/// </summary>
public class RetryPolicyFactory(
    IRetrySettingsProvider settingsProvider,
    ILogger<RetryPolicyFactory> logger) : IRetryPolicyFactory
{
    /// <summary>
    /// リクエストオブジェクトのコンテキストキー
    /// </summary>
    public const string ContextKey_Request = "RequestObject";

    /// <summary>
    /// キャンセルトークンのコンテキストキー
    /// </summary>
    public const string ContextKey_Token = "CancellationToken";

    /// <summary>
    /// ジッター値 [0.0, 1.0) を生成するプロバイダー（単体テストでの決定的な検証用に internal 公開）
    /// </summary>
    internal Func<double> JitterProvider { get; set; } = static () => Random.Shared.NextDouble();

    /// <summary>
    /// 最大リトライ回数
    /// </summary>
    private int MaxRetryCount => settingsProvider.RetryCount;

    /// <summary>
    /// 初回ベース待機時間（秒）
    /// </summary>
    private double InitialDelaySeconds => settingsProvider.RetryDelaySeconds;

    /// <summary>
    /// 共通のリトライポリシーの生成
    /// </summary>
    public AsyncPolicy CreatePolicy()
    {
        int maxRetryCount = MaxRetryCount;
        if (maxRetryCount <= 0)
        {
            return Policy.NoOpAsync();
        }

        return Policy
            .Handle<HttpRequestException>(ex =>
                ex.StatusCode is null
                    or HttpStatusCode.RequestTimeout
                    or HttpStatusCode.TooManyRequests
                    or >= HttpStatusCode.InternalServerError)
            .Or<TransientExternalApiException>()
            .Or<TaskCanceledException>(ex =>
                ex.InnerException is TimeoutException || !ex.CancellationToken.IsCancellationRequested)
            .Or<TimeoutException>()
            .RetryAsync(
                retryCount: maxRetryCount,
                onRetryAsync: async (exception, retryCount, context) =>
                {
                    var token = context.TryGetValue(ContextKey_Token, out var t) && t is CancellationToken ct
                        ? ct
                        : CancellationToken.None;

                    token.ThrowIfCancellationRequested();

                    string errorReason = exception switch
                    {
                        TransientExternalApiException te when !string.IsNullOrWhiteSpace(te.ErrorReason) => te.ErrorReason,
                        TransientExternalApiException => "一時的なAPIエラー",
                        HttpRequestException hre when hre.StatusCode.HasValue => $"HTTP {(int)hre.StatusCode}",
                        TaskCanceledException => "タイムアウト（応答なし）",
                        TimeoutException => "タイムアウト",
                        HttpRequestException => "通信エラー",
                        _ => "エラー"
                    };

                    var waitDuration = CalculateWaitDuration(exception, retryCount);

                    logger.LogWarning(exception,
                        "{ProcessName}へのリクエスト失敗 ([{ErrorReason}]) {Timespan:N1}秒後に再試行します。(試行回数: {RetryCount}/{MaxRetryCount})",
                        GetProcessName(context), errorReason, waitDuration.TotalSeconds, retryCount, maxRetryCount);

                    if (context.TryGetValue(ContextKey_Request, out var requestObj) &&
                        requestObj is IRetryableRequest request)
                    {
                        var remaining = waitDuration;

                        while (remaining.TotalSeconds > 0)
                        {
                            token.ThrowIfCancellationRequested();

                            await request.ReportProgressAction.InvokeEventSafelyAsync(
                                $"[{errorReason}] {Math.Ceiling(remaining.TotalSeconds)}秒後に再試行します... ({retryCount}/{maxRetryCount})");

                            var delayStep = remaining.TotalSeconds > 1.0
                                ? TimeSpan.FromSeconds(1)
                                : remaining;

                            await Task.Delay(delayStep, token);
                            remaining -= delayStep;
                        }

                        await request.ReportProgressAction.InvokeEventSafelyAsync(
                            $"再試行中... ({retryCount}/{maxRetryCount})");
                    }
                    else
                    {
                        await Task.Delay(waitDuration, token);
                    }
                });
    }

    /// <summary>
    /// 例外および試行回数から次回試行までの待機時間を算出
    /// </summary>
    internal TimeSpan CalculateWaitDuration(Exception exception, int retryCount)
    {
        var backoffDuration = TimeSpan.FromSeconds(InitialDelaySeconds * Math.Pow(2, retryCount - 1))
                            + TimeSpan.FromSeconds(JitterProvider());

        var retryAfter = ExtractRetryAfter(exception);
        return retryAfter ?? backoffDuration;
    }

    /// <summary>
    /// 例外に付与された Retry-After 待機時間の抽出
    /// </summary>
    private static TimeSpan? ExtractRetryAfter(Exception exception)
    {
        if (exception.Data.Contains(HttpResponseExtensions.RetryAfterDataKey) &&
            exception.Data[HttpResponseExtensions.RetryAfterDataKey] is TimeSpan headerDelay &&
            headerDelay > TimeSpan.Zero)
        {
            return headerDelay;
        }

        return null;
    }

    /// <summary>
    /// コンテキストからの処理名の取得
    /// </summary>
    private static string GetProcessName(Context context)
    {
        string processName = "処理";

        if (context.TryGetValue(ContextKey_Request, out var obj) && obj is IRetryableRequest req)
        {
            if (!string.IsNullOrEmpty(req.ProcessName))
            {
                processName = req.ProcessName;
            }
        }
        return processName;
    }
}
