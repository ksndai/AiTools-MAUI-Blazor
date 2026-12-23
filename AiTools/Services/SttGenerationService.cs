namespace AiTools.Services;

/// <summary>
/// 音声からテキスト生成タスクを管理するサービス
/// </summary>
public interface ISttGenerationService
{
    /// <summary>
    /// テキスト生成の実行
    /// </summary>
    Task<string> TranscribeAsync(SttGenerationRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// 音声からテキスト生成タスクを管理するサービスの実装クラス
/// </summary>
public sealed partial class SttGenerationService(
    ISttEngine sttEngine,
    IRetryPolicyFactory retryPolicyFactory) : ISttGenerationService
{
    /// <summary>
    /// 文字起こし処理の同時実行制御用セマフォ
    /// </summary>
    private static readonly ProgressSemaphore _sttSemaphore = new(1, 1);

    /// <summary>
    /// 音声テキスト変換サービス
    /// </summary>
    private readonly ISttEngine _sttEngine = sttEngine;

    /// <summary>
    /// テキスト生成の実行
    /// </summary>
    public async Task<string> TranscribeAsync(SttGenerationRequest request, CancellationToken cancellationToken)
    {
        // 検証
        request.EnsureValid();

        // 他の文字起こし処理が実行中の場合は完了を待つ
        await _sttSemaphore.WaitAsync(
            request.ReportProgressAction,
            "他の文字起こし処理完了を待機中...",
            cancellationToken: cancellationToken);

        try
        {
            // 実行コンテキストへの情報設定
            var context = new Context
            {
                [RetryPolicyFactory.ContextKey_Request] = request,
                [RetryPolicyFactory.ContextKey_Token] = cancellationToken
            };

            // 再試行ポリシーを適用した音声テキスト変換処理の実行
            string transcript = await retryPolicyFactory.CreatePolicy().ExecuteAsync(async (ctx, token) =>
            {
                return await _sttEngine.TranscribeAsync(request, token);

            }, context, cancellationToken);

            return transcript;
        }
        finally
        {
            // 文字起こし処理の完了後にセマフォを解放
            _sttSemaphore.Release();
        }
    }
}