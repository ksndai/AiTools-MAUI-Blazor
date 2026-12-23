namespace AiTools.Services;

/// <summary>
/// テキスト生成タスクの管理用サービス
/// </summary>
public interface ITextGenerationService
{
    /// <summary>
    /// テキスト生成処理の実行
    /// </summary>
    Task<TextGenerationResult> GenerateTextAsync(TextGenerationRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// テキスト生成タスクの具体的実装提供クラス
/// </summary>
public sealed partial class TextGenerationService(
    IAiProviderFactory aiProviderFactory,
    ISettingsService settingsService,
    ILlmLoggingService llmLogging,
    IRetryPolicyFactory retryPolicyFactory) : ITextGenerationService
{
    /// <summary>
    /// テキスト生成処理の同時実行制御用セマフォ
    /// </summary>
    private static readonly ProgressSemaphore _textSemaphore = new(
        ConcurrencyConstants.TextGenerations,
        ConcurrencyConstants.TextGenerations);

    /// <summary>
    /// 非同期でのテキスト生成処理
    /// </summary>
    public async Task<TextGenerationResult> GenerateTextAsync(TextGenerationRequest request, CancellationToken cancellationToken)
    {
        // リクエストの整合性を検証
        request.EnsureValid();

        // 他のテキスト生成処理が実行中の場合は完了を待つ
        await _textSemaphore.WaitAsync(
            request.ReportProgressAction,
            "他のテキスト生成処理完了を待機中...",
            cancellationToken: cancellationToken);

        try
        {
            // 現在の設定情報の取得
            var settings = settingsService.GetCurrentSettings();

            // 思考レベル設定
            request = request with { ThinkingLevel = request.ThinkingLevel ?? settings.Ai.ThinkingLevel };

            // 再試行ポリシー用コンテキストの構築
            var context = new Context
            {
                [RetryPolicyFactory.ContextKey_Request] = request,
                [RetryPolicyFactory.ContextKey_Token] = cancellationToken
            };

            // 指定プロバイダーの生成
            var provider = aiProviderFactory.CreateProvider(request.ProviderType);

            // 最大試行回数の計算（リトライ回数 + 初回試行）
            int maxAttempts = settings.Generation.RetryCount + 1;

            // 試行回数の初期化
            int attemptNumber = 0;

            // テキスト生成処理の実行
            var result = await retryPolicyFactory.CreatePolicy().ExecuteAsync(async (ctx, token) =>
            {
                attemptNumber++;
                var attemptStopwatch = Stopwatch.StartNew();

                var capture = new HttpBodyCapture();
                var currentRequest = request with { BodyCapture = capture };

                try
                {
                    // テスト用
                    //await Task.Delay(10000, token);
                    //var res = new TextGenerationResult(Text: "テストText", Thought: "テストThought");

                    var res = await provider.GenerateTextAsync(currentRequest, token);

                    if (string.IsNullOrWhiteSpace(res.Text))
                    {
                        throw new InvalidOperationException("テキスト生成結果が空でした。");
                    }

                    attemptStopwatch.Stop();

                    // 試行ごとの成功ログ
                    var logContext = new LlmLogContext(
                        request,
                        attemptStopwatch.ElapsedMilliseconds,
                        attemptNumber,
                        maxAttempts,
                        ResponseText: res.Text,
                        Thought: res.Thought,
                        RawRequestJson: capture.RequestBody,
                        RawResponseJson: capture.ResponseBody);

                    await llmLogging.LogAsync(logContext, isSuccess: true);
                    return res;
                }
                catch (Exception ex)
                {
                    attemptStopwatch.Stop();

                    // 試行ごとの失敗ログ
                    var logContext = new LlmLogContext(
                        request,
                        attemptStopwatch.ElapsedMilliseconds,
                        attemptNumber,
                        maxAttempts,
                        Exception: ex,
                        RawRequestJson: capture.RequestBody,
                        RawResponseJson: capture.ResponseBody);

                    await llmLogging.LogAsync(logContext, isSuccess: false);
                    throw;
                }
            }, context, cancellationToken);

            result = result with { Text = TextCleaner.PrepareText(result.Text) };
            return result;
        }
        finally
        {
            _textSemaphore.Release();
        }
    }
}