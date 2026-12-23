namespace AiTools.Services.Tts;

/// <summary>
/// 音声合成エンジンの基本インターフェース
/// </summary>
public interface ITtsEngine
{
    /// <summary>
    /// 音声データの非同期生成処理
    /// </summary>
    Task GenerateAudioAsync(TtsGenerationRequest request, CancellationToken token);
}

/// <summary>
/// APIを利用した音声合成エンジンの基底クラス
/// </summary>
public abstract class ApiTtsEngineBase(IWavTempManager wavTempManager) : ITtsEngine
{

    /// <summary>
    /// 音声データの非同期生成処理
    /// </summary>
    public async Task GenerateAudioAsync(TtsGenerationRequest request, CancellationToken token)
    {
        // 保存先ディレクトリの作成処理
        var destinationDir = Path.GetDirectoryName(request.DestinationFilePath);
        if (!string.IsNullOrEmpty(destinationDir) && !Directory.Exists(destinationDir))
        {
            Directory.CreateDirectory(destinationDir);
        }

        // 一時保存用ディレクトリの作成
        var rawTempDir = AudioPathHelper.GetRawTempDirectory();
        if (!Directory.Exists(rawTempDir))
        {
            Directory.CreateDirectory(rawTempDir);
        }

        // 一時ファイルのパス生成処理
        string mergedTempPath = AudioPathHelper.GetRawPcmPath(AudioConstants.Prefixes.MergedTemp, Guid.NewGuid());

        // 加工済み音声用の一時ファイルパス生成
        string processedTempPath = AudioPathHelper.GetRawPcmPath(AudioConstants.Prefixes.ProcessedTemp, Guid.NewGuid());

        // 保存用音声ファイルの一時パス生成
        string tempOpusPath = request.DestinationFilePath + AudioConstants.Paths.TempExtension;

        var tempFilePaths = new List<string>();

        try
        {
            // テキストのクレンジング処理
            request.TextItems = [.. request.TextItems.Select(item =>
                new TextItem(item.Speaker, TtsTextCleaner.CleanMarkdownForTts(item.ContentText)))];

            // 個別音声ファイルの生成
            tempFilePaths = await GenerateRawAudioFilesInternalAsync(request, token);

            token.ThrowIfCancellationRequested();

            // 生成した音声データの存在確認
            if (tempFilePaths.Count == 0)
            {
                throw new InvalidOperationException("一時PCMデータの生成に失敗しました。");
            }

            // 音声ファイルの連結処理
            await request.ReportProgressAction.InvokeEventSafelyAsync("音声連結中...");
            if (tempFilePaths.Count == 1)
            {
                FileHelper.DeleteFileSafe(mergedTempPath);
                File.Move(tempFilePaths[0], mergedTempPath);
                tempFilePaths.Clear();
            }
            else
            {
                await AudioUtility.ConcatPcmFilesWithCrossfadeAsync(
                    tempFilePaths,
                    mergedTempPath,
                    TtsConstants.SampleRate,
                    TtsConstants.Channels,
                    TtsConstants.CrossfadeDurationMs);
            }

            token.ThrowIfCancellationRequested();

            // 連結済み音声データに対する各種加工処理の適用
            await request.ReportProgressAction.InvokeEventSafelyAsync("音声加工中...");
            await AudioUtility.ProcessPcmFileAsync(
                mergedTempPath,
                processedTempPath,
                TtsConstants.SampleRate,
                TtsConstants.Channels,
                TtsConstants.FadeInDurationMs,
                TtsConstants.FadeOutDurationMs,
                TtsConstants.TrimStartDurationMs,
                TtsConstants.TrimEndDurationMs,
                token);

            token.ThrowIfCancellationRequested();

            // 保存用ファイル形式への変換処理
            string tempWavPath = AudioPathHelper.GetWavPath(request.AudioId);
            await request.ReportProgressAction.InvokeEventSafelyAsync("ファイル作成中...");
            await AudioUtility.ConvertRawPcmToWavAsync(
                processedTempPath,
                tempWavPath,
                TtsConstants.SampleRate,
                TtsConstants.Channels);

            // WAVファイル数を調整
            wavTempManager.CleanupWavTempDirectory();

            token.ThrowIfCancellationRequested();

            // WAVファイル作成後のコールバック処理
            if (request.OnWavCreatedAsync is not null)
            {
                await request.OnWavCreatedAsync();
            }

            // 音声データの圧縮および出力処理
            await request.ReportProgressAction.InvokeEventSafelyAsync("音声圧縮中...");
            using (var fileStream = FileStreamFactory.CreateSyncWriter(tempOpusPath))
            {
                await AudioUtility.EncodePcmFileToOpusAsync(
                    processedTempPath,
                    fileStream,
                    TtsConstants.SampleRate,
                    TtsConstants.Channels,
                    TtsConstants.OpusBitrate,
                    TtsConstants.OpusComplexity,
                    token);
            }

            token.ThrowIfCancellationRequested();

            // 完全にエンコードが成功した後に、本番ファイル名へ安全にリネーム
            File.Move(tempOpusPath, request.DestinationFilePath, overwrite: true);
        }
        finally
        {
            // 一時ファイルの削除処理
            foreach (var path in tempFilePaths)
            {
                FileHelper.DeleteFileSafe(path);
            }
            FileHelper.DeleteFileSafe(mergedTempPath);

            // 加工済み一時ファイルのクリーンアップ処理
            FileHelper.DeleteFileSafe(processedTempPath);

            // 圧縮済み一時ファイルのクリーンアップ処理
            FileHelper.DeleteFileSafe(tempOpusPath);
        }
    }

    /// <summary>
    /// 各テキスト項目に対応する個別音声ファイルの非同期生成処理
    /// </summary>
    protected abstract Task<List<string>> GenerateRawAudioFilesInternalAsync(
        TtsGenerationRequest request,
        CancellationToken token);
}