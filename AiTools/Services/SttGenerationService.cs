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
    IGeminiService geminiService,
    IRetryService retryService) : ISttGenerationService
{
    private static readonly ProgressSemaphore _sttSemaphore = new(
        ConcurrencyConstants.SttGenerations,
        ConcurrencyConstants.SttGenerations);

    public async Task<string> TranscribeAsync(SttGenerationRequest request, CancellationToken cancellationToken)
    {
        request.EnsureValid();

        await _sttSemaphore.WaitAsync(
            request.ReportProgressAction,
            "他の文字起こし処理完了を待機中...",
            cancellationToken: cancellationToken);

        try
        {
            return await retryService.ExecuteAsync(
                token => geminiService.TranscribeAudioAsync(request, token),
                request,
                cancellationToken);
        }
        finally
        {
            _sttSemaphore.Release();
        }
    }
}