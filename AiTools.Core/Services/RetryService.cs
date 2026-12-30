namespace AiTools.Core.Services;

public interface IRetryService
{
    Task<TResult> ExecuteAsync<TResult>(
        Func<CancellationToken, Task<TResult>> action,
        IRetryableRequest? request = null,
        CancellationToken cancellationToken = default);
}

public class RetryService(
    IAppSettingsProvider settingsProvider) : IRetryService
{
    // 単体テストでの決定的な検証用に internal 公開
    internal Func<double> JitterProvider { get; set; } = static () => Random.Shared.NextDouble();

    public async Task<TResult> ExecuteAsync<TResult>(
        Func<CancellationToken, Task<TResult>> action,
        IRetryableRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        // 実行中に設定変更されても試行回数と進捗分母がぶれないよう開始時に確定
        int maxRetryCount = Math.Max(0, settingsProvider.GetCurrentSettings().Generation.RetryCount);

        for (int retryCount = 0; ; retryCount++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                return await action(cancellationToken);
            }
            catch (Exception ex) when (retryCount < maxRetryCount && !cancellationToken.IsCancellationRequested && IsRetryable(ex))
            {
                await WaitBeforeRetryAsync(ex, retryCount + 1, maxRetryCount, request, cancellationToken);
            }
        }
    }

    internal TimeSpan CalculateWaitDuration(int retryCount)
    {
        double initialDelaySeconds = settingsProvider.GetCurrentSettings().Generation.RetryDelaySeconds;
        return TimeSpan.FromSeconds(initialDelaySeconds * Math.Pow(2, retryCount - 1))
             + TimeSpan.FromSeconds(JitterProvider());
    }

    private async Task WaitBeforeRetryAsync(
        Exception exception,
        int retryCount,
        int maxRetryCount,
        IRetryableRequest? request,
        CancellationToken cancellationToken)
    {
        string processName = !string.IsNullOrEmpty(request?.ProcessName) ? request.ProcessName : "処理";
        string errorReason = exception switch
        {
            HttpRequestException { StatusCode: { } statusCode } => $"HTTP {(int)statusCode}",
            TaskCanceledException => "タイムアウト（応答なし）",
            TimeoutException => "タイムアウト",
            HttpRequestException => "通信エラー",
            _ => "エラー"
        };

        var waitDuration = CalculateWaitDuration(retryCount);

        AppLog.Warning(exception,
            $"{processName}へのリクエスト失敗 ([{errorReason}]) {waitDuration.TotalSeconds:N1}秒後に再試行します。(試行回数: {retryCount}/{maxRetryCount})");

        if (request is not null)
        {
            var remaining = waitDuration;

            while (remaining.TotalSeconds > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();

                await request.ReportProgressAction.InvokeEventSafelyAsync(
                    $"[{errorReason}] {Math.Ceiling(remaining.TotalSeconds)}秒後に再試行します... ({retryCount}/{maxRetryCount})");

                var delayStep = remaining.TotalSeconds > 1.0
                    ? TimeSpan.FromSeconds(1)
                    : remaining;

                await Task.Delay(delayStep, cancellationToken);
                remaining -= delayStep;
            }

            await request.ReportProgressAction.InvokeEventSafelyAsync(
                $"再試行中... ({retryCount}/{maxRetryCount})");
        }
        else
        {
            await Task.Delay(waitDuration, cancellationToken);
        }
    }

    private static bool IsRetryable(Exception exception) => exception switch
    {
        HttpRequestException ex => ex.StatusCode is null
            or HttpStatusCode.RequestTimeout
            or HttpStatusCode.TooManyRequests
            or >= HttpStatusCode.InternalServerError,
        // HttpClient のタイムアウト起因のみ再試行対象とし、呼び出し元の明示キャンセルは除外
        TaskCanceledException ex => ex.InnerException is TimeoutException || !ex.CancellationToken.IsCancellationRequested,
        TimeoutException => true,
        _ => false
    };
}
