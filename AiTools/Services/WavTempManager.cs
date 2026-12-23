namespace AiTools.Services;

/// <summary>
/// 再生用の一時WAVファイルを管理するサービスインターフェース
/// </summary>
public interface IWavTempManager
{
    /// <summary>
    /// 再生用一時WAVファイルの準備
    /// </summary>
    Task<string?> PrepareWavFileAsync(Guid audioId);

    /// <summary>
    /// 指定された音声の一時WAVファイルの削除
    /// </summary>
    void DeleteTempWavFile(Guid audioId);

    /// <summary>
    /// すべての一時WAVファイルの削除
    /// </summary>
    void DeleteAllTempWavFiles();

    /// <summary>
    /// 指定された件数を維持するように古い一時WAVファイルを削除
    /// </summary>
    void CleanupWavTempDirectory();
}

/// <summary>
/// 一時WAVファイルのキャッシュ管理を行うサービス実装クラス
/// </summary>
public class WavTempManager(
    IActiveAudioTracker activeAudioTracker,
    ILogger<WavTempManager> logger) : IWavTempManager
{
    /// <summary>
    /// 非同期デコード排他制御用セマフォ
    /// </summary>
    private readonly SemaphoreSlim _decodeSemaphore = new(1, 1);

    /// <summary>
    /// 排他制御用ロックオブジェクト
    /// </summary>
    private readonly Lock _lock = new();

    /// <summary>
    /// 保持する最大WAVファイル数
    /// </summary>
    public const int MaxWavFiles = 10;

    /// <summary>
    /// 再生用一時WAVファイルの準備
    /// </summary>
    public async Task<string?> PrepareWavFileAsync(Guid audioId)
    {
        // 一時出力先ディレクトリの自動生成
        var wavTempDir = AudioPathHelper.GetWavTempDirectory();
        if (!Directory.Exists(wavTempDir))
        {
            Directory.CreateDirectory(wavTempDir);
        }

        // 同時デコードを防止するためのセマフォ取得
        await _decodeSemaphore.WaitAsync();

        string tempWavPath;

        try
        {
            // 既存のWAV一時ファイルが存在する場合はそれを返す
            var existingWav = AudioPathHelper.FindWavPath(audioId);
            if (existingWav is not null)
            {
                // キャッシュ保護のための最終書込日時変更
                try
                {
                    File.SetLastWriteTime(existingWav, DateTime.Now);
                    logger.LogDebug("既存のWAV一時ファイルの更新日時を更新しました: {Path}", existingWav);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "WAV一時ファイルの更新日時更新に失敗しました: {Path}", existingWav);
                }
                return existingWav;
            }

            // WAV一時ファイルが存在しない場合は、Opusファイルを探してデコードする
            var opusFilePath = AudioPathHelper.FindOpusPath(audioId);
            if (opusFilePath is null)
            {
                logger.LogError("再生元の音声ファイル（WAVおよびOpus）が見つかりません: {audioId}", audioId);
                return null;
            }

            // OpusからWAVへのデコード処理
            tempWavPath = AudioPathHelper.GetWavPath(audioId);
            logger.LogDebug("WAVへのデコードをバックグラウンドで開始します: {Path}", tempWavPath);
            await Task.Run(() =>
            {
                FileHelper.WriteAtomically(tempWavPath, wavStream =>
                {
                    using var opusStream = FileStreamFactory.CreateSyncReader(opusFilePath);
                    OpusToWavDecoder.DecodeOpusToWav(
                        opusStream,
                        wavStream,
                        TtsConstants.SampleRate,
                        TtsConstants.Channels);
                });
            });
        }
        finally
        {
            // セマフォの解放
            _decodeSemaphore.Release();
        }

        // ディレクトリ内の自動クリーンアップ
        CleanupWavTempDirectory();

        return tempWavPath;
    }

    /// <summary>
    /// 指定された音声の一時WAVファイルの削除
    /// </summary>
    public void DeleteTempWavFile(Guid audioId)
    {
        // 指定された一時ファイルの削除処理
        var tempWavPath = AudioPathHelper.GetWavPath(audioId);
        FileHelper.DeleteFileSafe(tempWavPath);
    }

    /// <summary>
    /// すべての一時WAVファイルの削除
    /// </summary>
    public void DeleteAllTempWavFiles()
    {
        // ディレクトリ全体の同期的な削除処理
        lock (_lock)
        {
            var wavTempDir = AudioPathHelper.GetWavTempDirectory();
            if (Directory.Exists(wavTempDir))
            {
                try
                {
                    Directory.Delete(wavTempDir, true);
                    logger.LogDebug("一時WAVディレクトリ内のファイルをすべて削除しました。");
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "一時WAVディレクトリの削除に失敗しました。");
                }
            }
        }
    }

    /// <summary>
    /// 指定された件数を維持するように古い一時WAVファイルを削除
    /// </summary>
    public void CleanupWavTempDirectory()
    {
        // 件数制限に基づく古いキャッシュファイルの同期的なローテーション処理
        lock (_lock)
        {
            var wavTempDir = AudioPathHelper.GetWavTempDirectory();
            if (!Directory.Exists(wavTempDir))
            {
                return;
            }

            try
            {
                // 再生中のオーディオIDを取得して、削除対象から除外するための準備
                Guid? activeAudioId = activeAudioTracker.CurrentAudioId;

                // 更新日時の古い順によるファイルリストの取得
                var directoryInfo = new DirectoryInfo(wavTempDir);
                var wavFiles = directoryInfo.GetFiles("*" + AudioConstants.Paths.WavExtension)
                                           .OrderBy(f => f.LastWriteTime)
                                           .ToList();

                // 再生中のファイルを削除対象から除外
                if (activeAudioId.HasValue)
                {
                    var activeFileName = activeAudioId.Value.ToString();
                    wavFiles = [.. wavFiles.Where(f => !f.Name.Contains(activeFileName, StringComparison.OrdinalIgnoreCase))];
                }

                // 上限超過分の古いファイルのローテーション削除
                if (wavFiles.Count > MaxWavFiles)
                {
                    int deleteCount = wavFiles.Count - MaxWavFiles;
                    logger.LogDebug("WAV一時ファイルが上限 {Max} を超えています。古い {Count} 個を削除します。", MaxWavFiles, deleteCount);

                    for (int i = 0; i < deleteCount; i++)
                    {
                        FileHelper.DeleteFileSafe(wavFiles[i].FullName);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "WAV一時ディレクトリのクリーンアップ中にエラーが発生しました。");
            }
        }
    }
}