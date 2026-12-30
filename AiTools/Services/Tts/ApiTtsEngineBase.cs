namespace AiTools.Services.Tts;

/// <summary>
/// 音声合成エンジンの基本インターフェース
/// </summary>
public interface ITtsEngine
{
    /// <summary>
    /// 音声データの非同期生成処理
    /// </summary>
    Task<TimeSpan> GenerateAudioAsync(TtsGenerationRequest request, CancellationToken token);
}

/// <summary>
/// APIを利用した音声合成エンジンの基底クラス
/// </summary>
public abstract class ApiTtsEngineBase(
    IRetryService retryService,
    IAudioEncoderService audioEncoderService) : ITtsEngine
{

    /// <summary>
    /// 音声データの非同期生成処理
    /// </summary>
    public async Task<TimeSpan> GenerateAudioAsync(TtsGenerationRequest request, CancellationToken token)
    {
        var destinationDir = Path.GetDirectoryName(request.DestinationFilePath);
        if (!string.IsNullOrEmpty(destinationDir) && !Directory.Exists(destinationDir))
        {
            Directory.CreateDirectory(destinationDir);
        }

        var rawTempDir = AudioPathHelper.GetRawTempDirectory();
        if (!Directory.Exists(rawTempDir))
        {
            Directory.CreateDirectory(rawTempDir);
        }

        // MediaTranscoderにWAV形式と認識させるため一時WAVは.wav拡張子で一時ディレクトリへ出力
        string tempWavPath = Path.Combine(rawTempDir, $"wav_{Guid.NewGuid()}.wav");
        string tempM4aPath = request.DestinationFilePath + AudioConstants.Paths.TempExtension;
        string? mergedTempPath = null;
        var tempFilePaths = new List<string>();

        try
        {
            // 呼び出し元のリクエストを破壊せずクレンジング済みテキストを作成
            var cleanedRequest = request with
            {
                TextItems = [.. request.TextItems.Select(item =>
                    new TextItem(item.Speaker, TtsTextCleaner.CleanMarkdownForTts(item.ContentText)))]
            };

            // 外部API通信部のみリトライ対象とする
            tempFilePaths = await retryService.ExecuteAsync(
                ct => GenerateRawAudioFilesInternalAsync(cleanedRequest, ct),
                cleanedRequest,
                token);

            token.ThrowIfCancellationRequested();

            if (tempFilePaths.Count == 0)
            {
                throw new InvalidOperationException("一時PCMデータの生成に失敗しました。");
            }

            string inputPcmPath;
            if (tempFilePaths.Count == 1)
            {
                inputPcmPath = tempFilePaths[0];
            }
            else
            {
                await request.ReportProgressAction.InvokeEventSafelyAsync("音声連結中...");
                mergedTempPath = AudioPathHelper.GetRawPcmPath(AudioConstants.Prefixes.MergedTemp, Guid.NewGuid());
                await AudioUtility.ConcatPcmFilesWithCrossfadeAsync(
                    tempFilePaths,
                    mergedTempPath,
                    TtsConstants.SampleRate,
                    TtsConstants.Channels,
                    TtsConstants.CrossfadeDurationMs,
                    token);
                foreach (var path in tempFilePaths)
                {
                    FileHelper.DeleteFileSafe(path);
                }
                tempFilePaths.Clear();
                inputPcmPath = mergedTempPath;
            }

            token.ThrowIfCancellationRequested();

            await request.ReportProgressAction.InvokeEventSafelyAsync("音声ファイル作成中...");
            TimeSpan duration = await AudioUtility.ProcessPcmToWavAsync(
                inputPcmPath,
                tempWavPath,
                TtsConstants.SampleRate,
                TtsConstants.Channels,
                TtsConstants.FadeInDurationMs,
                TtsConstants.FadeOutDurationMs,
                TtsConstants.TrimStartDurationMs,
                TtsConstants.TrimEndDurationMs,
                TtsConstants.AddSilenceStartMs,
                TtsConstants.AddSilenceEndMs,
                token);
            FileHelper.DeleteFileSafe(inputPcmPath);

            token.ThrowIfCancellationRequested();

            await audioEncoderService.EncodeWavToM4aAsync(
                tempWavPath,
                tempM4aPath,
                TtsConstants.SampleRate,
                TtsConstants.Channels,
                token);
            FileHelper.DeleteFileSafe(tempWavPath);

            token.ThrowIfCancellationRequested();

            File.Move(tempM4aPath, request.DestinationFilePath, overwrite: true);
            return duration;
        }
        finally
        {
            foreach (var path in tempFilePaths)
            {
                FileHelper.DeleteFileSafe(path);
            }
            FileHelper.DeleteFileSafe(mergedTempPath);
            FileHelper.DeleteFileSafe(tempWavPath);
            FileHelper.DeleteFileSafe(tempM4aPath);
        }
    }

    /// <summary>
    /// 各テキスト項目に対応する個別音声ファイルの非同期生成処理
    /// </summary>
    protected abstract Task<List<string>> GenerateRawAudioFilesInternalAsync(
        TtsGenerationRequest request,
        CancellationToken token);
}