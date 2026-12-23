namespace AiTools.Services;

/// <summary>
/// 音声キャッシュおよび一時物理ファイルのライフサイクル管理、外部出力、およびDBとの整合性管理
/// </summary>
public interface IAudioFileManager
{
    /// <summary>
    /// 音声ファイルの物理メタデータの解析およびDBキャッシュへの登録
    /// </summary>
    Task RegisterAudioAsync(Guid audioId);

    /// <summary>
    /// 音声ファイルの物理データおよびDBレコードの削除
    /// </summary>
    Task DeleteAudioAsync(Guid audioId);

    /// <summary>
    /// すべての音声キャッシュ、一時フォルダ、およびDBレコードのクリア
    /// </summary>
    Task DeleteAllAudioAsync();

    /// <summary>
    /// 音声ファイルのローカル領域への保存
    /// </summary>
    Task<bool> DownloadAudioAsync(Guid audioId, string fileName);

    /// <summary>
    /// 保護対象外の参照喪失音声データおよび物理ファイルの消去
    /// </summary>
    Task<int> CleanupOrphanedAudioAsync();

    /// <summary>
    /// 指定IDに対応する物理ファイルのディスクからの削除
    /// </summary>
    void DeletePhysicalFiles(Guid audioId);

    /// <summary>
    /// すべての物理音声キャッシュファイルおよび一時WAVファイルの削除
    /// </summary>
    void DeleteAllPhysicalFiles();

    /// <summary>
    /// 登録済み総キャッシュレコード数の取得
    /// </summary>
    Task<int> GetAudioCountAsync(AppPage? page = null, Guid? id = null);

    /// <summary>
    /// 物理ファイル整合性を維持したページング音声情報の取得
    /// </summary>
    Task<List<DisplayAudioInfo>> GetAudioFilesPagedAsync(int startIndex, int count, AppPage? page = null, Guid? id = null);

    /// <summary>
    /// ZIPアーカイブへの指定音声ファイルの書き出し
    /// </summary>
    Task ExportAudioToZipAsync(Guid audioId, ZipArchive archive, string entryPath);

    /// <summary>
    /// ZIPアーカイブエントリからの物理音声キャッシュファイルの復元
    /// </summary>
    Task ImportAudioFromZipAsync(ZipArchiveEntry entry, Guid audioId);

    /// <summary>
    /// 複数音声ファイルの一括安全削除
    /// </summary>
    Task DeleteAudiosAsync(IEnumerable<Guid> audioIds);

    /// <summary>
    /// 残存する一時音声ファイルのクリーンアップ処理
    /// </summary>
    void CleanupTemporaryAudioDirectories();

    /// <summary>
    /// 指定された履歴IDに紐づく一時YouTube音声ファイルの削除
    /// </summary>
    void DeleteYouTubeAudioFiles(Guid historyId);

    /// <summary>
    /// すべての一時YouTube音声ファイルの削除
    /// </summary>
    void DeleteAllYouTubeAudioFiles();
}

/// <summary>
/// 音声キャッシュおよび一時物理ファイルのライフサイクル管理、外部出力、およびDBとの整合性管理の実装
/// </summary>
public class AudioFileManager(
    IAudioCacheService audioCacheService,
    IFileSaver fileSaver,
    IWavTempManager wavTempManager,
    ILogger<AudioFileManager> logger) : IAudioFileManager
{
    /// <summary>
    /// 音声ファイルの物理メタデータの解析およびDBキャッシュへの登録
    /// </summary>
    public async Task RegisterAudioAsync(Guid audioId)
    {
        // 物理ファイルの存在確認
        var physicalPath = AudioPathHelper.FindPlayablePath(audioId)
            ?? throw new Exception($"登録対象の音声ファイルが存在しません。{audioId}");

        try
        {
            // 音声ファイルの再生時間取得
            TimeSpan duration;
            using (var tfile = TagLib.File.Create(physicalPath))
            {
                duration = tfile.Properties.Duration;
            }

            // キャッシュ情報データベース登録
            await audioCacheService.AddAudioEntryAsync(audioId, duration);
        }
        catch (Exception ex)
        {
            // メタデータ登録失敗ログ出力
            logger.LogError(ex, "音声メタデータの登録に失敗しました。ID: {AudioId}", audioId);
            throw;
        }
    }

    /// <summary>
    /// 音声ファイルの物理データおよびDBレコードの削除
    /// </summary>
    public async Task DeleteAudioAsync(Guid audioId)
    {
        try
        {
            // データベースレコードおよび物理ファイルの削除処理
            await audioCacheService.DeleteAudioFileAsync(audioId);
            DeletePhysicalFiles(audioId);
        }
        catch (Exception ex)
        {
            // エラーログ出力
            logger.LogError(ex, "音声ファイルの削除処理中にエラーが発生しました。ID: {AudioId}", audioId);
            throw;
        }
    }

    /// <summary>
    /// すべての音声キャッシュ、一時フォルダ、およびDBレコードのクリア
    /// </summary>
    public async Task DeleteAllAudioAsync()
    {
        try
        {
            // データベースレコードのクリア
            await audioCacheService.DeleteAllAudioFilesAsync();

            // 物理ファイルのクリア
            DeleteAllPhysicalFiles();
        }
        catch (Exception ex)
        {
            // エラーログ出力
            logger.LogError(ex, "全音声ファイルのクリアに失敗しました。");
            throw;
        }
    }

    /// <summary>
    /// 音声ファイルのローカル領域への保存
    /// </summary>
    public async Task<bool> DownloadAudioAsync(Guid audioId, string fileName)
    {
        try
        {
            // 物理ファイルの存在確認
            var sourcePath = AudioPathHelper.FindOpusPath(audioId);
            if (sourcePath is null)
            {
                logger.LogWarning("外部保存用のソースファイルが見つかりません。ID: {AudioId}", audioId);
                return false;
            }

            // 保存先ファイル名の決定
            var safeFileName = FileHelper.GetDisplayAudioFileName(fileName);

            // ファイル保存処理の実行
            await using var stream = File.OpenRead(sourcePath);
            var result = await fileSaver.SaveToDownloadsAsync(safeFileName, stream);

            return result.IsSuccessful;
        }
        catch (Exception ex)
        {
            // 保存エラーログ出力
            logger.LogError(ex, "音声ファイルの外部保存に失敗しました。ID: {AudioId}", audioId);
            return false;
        }
    }

    /// <summary>
    /// 保護対象外の参照喪失音声データおよび物理ファイルの消去
    /// </summary>
    public async Task<int> CleanupOrphanedAudioAsync()
    {
        try
        {
            // 参照を持たない孤立キャッシュレコードの削除
            var deletedDbIds = await audioCacheService.DeleteOrphanedAudioEntriesAsync();
            foreach (var id in deletedDbIds)
            {
                DeletePhysicalFiles(id);
            }

            int physicalDeletedCount = deletedDbIds.Count;

            // ファイルが存在しない未完了DBレコードの削除
            var validDbIds = await audioCacheService.GetValidAudioIdsAsync();
            foreach (var id in validDbIds)
            {
                if (AudioPathHelper.FindOpusPath(id) is null)
                {
                    await audioCacheService.DeleteAudioFileAsync(id);
                    DeletePhysicalFiles(id);
                    logger.LogWarning("未完了の音声DBレコードをクリーンアップしました。ID: {AudioId}", id);
                }
            }

            // DBに存在しない孤立ファイルの削除
            var cacheDir = AudioPathHelper.GetCacheDirectory();
            if (Directory.Exists(cacheDir))
            {
                var allFilePaths = Directory.GetFiles(cacheDir, "*" + AudioConstants.Paths.CacheExtension);
                var currentValidDbIds = (await audioCacheService.GetValidAudioIdsAsync()).ToHashSet();

                foreach (var path in allFilePaths)
                {
                    var fileName = Path.GetFileNameWithoutExtension(path);
                    if (Guid.TryParse(fileName, out var fileGuid))
                    {
                        if (!currentValidDbIds.Contains(fileGuid))
                        {
                            FileHelper.DeleteFileSafe(path);
                            physicalDeletedCount++;
                        }
                    }
                }
            }

            return physicalDeletedCount;
        }
        catch (Exception ex)
        {
            // クリーンアップエラーログ出力
            logger.LogError(ex, "孤立音声ファイルのクリーンアップ中にエラーが発生しました。");
            return 0;
        }
    }

    /// <summary>
    /// 指定IDに対応する物理ファイルのディスクからの削除
    /// </summary>
    public void DeletePhysicalFiles(Guid audioId)
    {
        // 物理ファイルおよび再生用一時ファイルの削除処理
        var filePath = AudioPathHelper.FindOpusPath(audioId);
        if (filePath is not null)
        {
            FileHelper.DeleteFileSafe(filePath);
        }
        wavTempManager.DeleteTempWavFile(audioId);
    }

    /// <summary>
    /// すべての物理音声キャッシュファイルおよび一時WAVファイルの削除
    /// </summary>
    public void DeleteAllPhysicalFiles()
    {
        // 音声キャッシュディレクトリのクリア
        var cacheDir = AudioPathHelper.GetCacheDirectory();
        if (Directory.Exists(cacheDir))
        {
            Directory.Delete(cacheDir, true);
            Directory.CreateDirectory(cacheDir);
        }

        // WAV一時ディレクトリのクリア
        wavTempManager.DeleteAllTempWavFiles();
    }

    /// <summary>
    /// 登録済み総キャッシュレコード数の取得
    /// </summary>
    public Task<int> GetAudioCountAsync(AppPage? page = null, Guid? id = null)
    {
        // 総キャッシュレコード数の問い合わせ
        return audioCacheService.GetAudioCountAsync(page, id);
    }

    /// <summary>
    /// 物理ファイル整合性を維持したページング音声情報の取得
    /// </summary>
    public async Task<List<DisplayAudioInfo>> GetAudioFilesPagedAsync(int startIndex, int count, AppPage? page = null, Guid? id = null)
    {
        // データベースからのページング情報取得
        var dbDtoList = await audioCacheService.GetAudioFilesPagedAsync(startIndex, count, page, id);

        // 表示用データモデルへのマッピングおよび一時ファイル確認
        return [.. dbDtoList.Select(dto =>
        {
            var opusPath = AudioPathHelper.FindOpusPath(dto.AudioId);
            long? opusSize = opusPath is not null ? new FileInfo(opusPath).Length : null;

            var tempWavPath = AudioPathHelper.FindWavPath(dto.AudioId);
            long? wavSize = tempWavPath is not null ? new FileInfo(tempWavPath!).Length : null;

            return new DisplayAudioInfo
            {
                ReferenceId = dto.ReferenceId,
                AudioInfo = new AudioCacheInfo(
                    dto.AudioId,
                    dto.CreatedAt,
                    opusSize,
                    dto.Duration
                ),
                HistoryId = dto.HistoryId,
                Title = dto.Title,
                Page = dto.Page,
                TaskType = dto.TaskType,
                IsEnabled = dto.IsEnabled,
                WavSize = wavSize
            };
        })];
    }

    /// <summary>
    /// ZIPアーカイブへの指定音声ファイルの書き出し
    /// </summary>
    public async Task ExportAudioToZipAsync(Guid audioId, ZipArchive archive, string entryPath)
    {
        // 物理ファイルの存在確認
        var filePath = AudioPathHelper.FindOpusPath(audioId);
        if (filePath is null)
        {
            return;
        }

        // ZIPアーカイブへのストリーム出力処理
        var audioEntry = archive.CreateEntry(entryPath, CompressionLevel.NoCompression);
        using var entryStream = audioEntry.Open();
        await using var fs = FileStreamFactory.CreateAsyncReader(filePath);
        await fs.CopyToAsync(entryStream);
    }

    /// <summary>
    /// ZIPアーカイブエントリからの物理音声キャッシュファイルの復元
    /// </summary>
    public async Task ImportAudioFromZipAsync(ZipArchiveEntry entry, Guid audioId)
    {
        // キャッシュ格納フォルダの作成
        var cacheDir = AudioPathHelper.GetCacheDirectory();
        if (!Directory.Exists(cacheDir))
        {
            Directory.CreateDirectory(cacheDir);
        }

        // 宛先への音声データの書き込み処理
        var filePath = AudioPathHelper.FindOpusPath(audioId);
        if (filePath is null)
        {
            string destPath = AudioPathHelper.GetOpusPath(audioId);
            await FileHelper.WriteAtomicallyAsync(destPath, async ds =>
            {
                using var es = entry.Open();
                await es.CopyToAsync(ds);
            });
        }
    }

    /// <summary>
    /// 複数音声ファイルの一括安全削除
    /// </summary>
    public async Task DeleteAudiosAsync(IEnumerable<Guid> audioIds)
    {
        // 対象データ配列の取得確認
        var idList = audioIds.ToList();
        if (idList.Count == 0)
        {
            return;
        }

        try
        {
            // 全対象に対するデータベースおよび物理ファイル削除処理
            foreach (var id in idList)
            {
                // DB削除
                await audioCacheService.DeleteAudioFileAsync(id);
                // 物理削除
                DeletePhysicalFiles(id);
            }
        }
        catch (Exception ex)
        {
            // 一括削除エラーログ出力
            logger.LogError(ex, "複数音声ファイルの一括削除中にエラーが発生しました。");
            throw;
        }
    }

    /// <summary>
    /// 残存する一時音声ファイルのクリーンアップ処理
    /// </summary>
    public void CleanupTemporaryAudioDirectories()
    {
        // 一時RAWディレクトリの完全消去
        var rawTempDir = AudioPathHelper.GetRawTempDirectory();
        if (Directory.Exists(rawTempDir))
        {
            try
            {
                Directory.Delete(rawTempDir, true);
                logger.LogDebug("一時RAWディレクトリを初期クリーンアップしました。");
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "一時RAWディレクトリのクリアに失敗しました。");
            }
        }

        // キャッシュディレクトリ内に残存した書き込み中一時ファイルのクリーンアップ
        var cacheDir = AudioPathHelper.GetCacheDirectory();
        if (Directory.Exists(cacheDir))
        {
            var tmpFiles = Directory.GetFiles(cacheDir, "*" + AudioConstants.Paths.TempExtension);
            foreach (var tmpFile in tmpFiles)
            {
                FileHelper.DeleteFileSafe(tmpFile);
            }
        }

        // 一時YouTube音声ディレクトリ内に残存した書き込み中一時ファイルのクリーンアップ
        var youtubeAudioTempDir = AudioPathHelper.GetYouTubeAudioTempDirectory();
        if (Directory.Exists(youtubeAudioTempDir))
        {
            var tmpFiles = Directory.GetFiles(youtubeAudioTempDir, "*" + AudioConstants.Paths.TempExtension);
            foreach (var tmpFile in tmpFiles)
            {
                FileHelper.DeleteFileSafe(tmpFile);
            }
        }
    }

    /// <summary>
    /// 指定された履歴IDに紐づく一時YouTube音声ファイルの削除
    /// </summary>
    public void DeleteYouTubeAudioFiles(Guid historyId)
    {
        var dir = AudioPathHelper.GetYouTubeAudioTempDirectory();
        if (!Directory.Exists(dir))
        {
            return;
        }

        foreach (var path in Directory.EnumerateFiles(dir, $"{historyId}.*"))
        {
            FileHelper.DeleteFileSafe(path);
        }
    }

    /// <summary>
    /// すべての一時YouTube音声ファイルの削除
    /// </summary>
    public void DeleteAllYouTubeAudioFiles()
    {
        var dir = AudioPathHelper.GetYouTubeAudioTempDirectory();
        if (Directory.Exists(dir))
        {
            try
            {
                Directory.Delete(dir, true);
                logger.LogDebug("一時YouTube音声ディレクトリをすべて削除しました。");
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "一時YouTube音声ディレクトリの削除に失敗しました。");
            }
        }
    }
}
