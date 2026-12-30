namespace AiTools.Services.Tts;

/// <summary>
/// Gemini APIによる音声合成エンジン機能
/// </summary>
public sealed class GeminiTtsEngine(
    IGeminiService geminiService,
    IRetryService retryService,
    IAudioEncoderService audioEncoderService) : ApiTtsEngineBase(retryService, audioEncoderService)
{
    /// <summary>
    /// 音声生データの生成および保存処理
    /// </summary>
    protected override async Task<List<string>> GenerateRawAudioFilesInternalAsync(
        TtsGenerationRequest request,
        CancellationToken token)
    {
        var tempFilePaths = new List<string>();

        // 出力用一時ファイルのパス生成
        string tempPath = AudioPathHelper.GetRawPcmPath(AudioConstants.Prefixes.GeminiRaw, Guid.NewGuid());
        tempFilePaths.Add(tempPath);

        try
        {
            // 音声データのストリーム書き込み（例外時にファイルハンドルを閉じてから削除できるようスコープを限定）
            await using (var fs = FileStreamFactory.CreateAsyncWriter(tempPath))
            {
                await geminiService.GenerateSpeechToStreamAsync(request, fs, token);
            }

            return tempFilePaths;
        }
        catch (Exception)
        {
            FileHelper.DeleteFileSafe(tempPath);
            throw;
        }
    }
}