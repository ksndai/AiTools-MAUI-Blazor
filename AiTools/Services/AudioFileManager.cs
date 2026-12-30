namespace AiTools.Services;

/// <summary>
/// 音声キャッシュおよび一時物理ファイルのライフサイクル管理、外部出力、およびDBとの整合性管理
/// </summary>
public interface IAudioFileManager
{
    /// <summary>
    /// 音声ファイルのDBキャッシュへの登録（同一履歴・タスクの旧音声があれば停止・物理削除）
    /// </summary>
    Task RegisterAudioAsync(Guid audioId, Guid historyId, TaskType taskType, TimeSpan duration);

    /// <summary>
    /// 音声ファイルの再生停止・DBレコードおよび物理データの削除
    /// </summary>
    Task DeleteAudioAsync(Guid audioId);

    /// <summary>
    /// 再生停止およびすべての音声キャッシュ・DBレコードのクリア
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
    /// 指定IDの再生停止および物理ファイルのディスクからの削除
    /// </summary>
    Task DeletePhysicalFilesAsync(Guid audioId);

    /// <summary>
    /// 再生停止およびすべての物理音声キャッシュファイルの削除
    /// </summary>
    Task DeleteAllPhysicalFilesAsync();

    /// <summary>
    /// 登録済み総キャッシュレコード数の取得
    /// </summary>
    Task<int> GetAudioCountAsync(AppPage? page = null, Guid? id = null);

    /// <summary>
    /// 物理ファイル整合性を維持したページング音声情報の取得
    /// </summary>
    Task<List<DisplayAudioInfo>> GetAudioFilesPagedAsync(int startIndex, int count, AppPage? page = null, Guid? id = null);

    /// <summary>
    /// 残存する一時音声ファイルのクリーンアップ処理
    /// </summary>
    void CleanupTemporaryAudioDirectories();
}

/// <summary>
/// 音声キャッシュおよび一時物理ファイルのライフサイクル管理、外部出力、およびDBとの整合性管理の実装
/// </summary>
public class AudioFileManager(
    IAudioCacheService audioCacheService,
    IAudioPlaybackService audioPlaybackService,
    IFileSaver fileSaver) : IAudioFileManager
{
    public async Task RegisterAudioAsync(Guid audioId, Guid historyId, TaskType taskType, TimeSpan duration)
    {
        if (AudioPathHelper.FindAudioPath(audioId) is null)
        {
            throw new Exception($"登録対象の音声ファイルが存在しません。{audioId}");
        }

        try
        {
            var replacedAudioId = await audioCacheService.UpsertAudioEntryAsync(audioId, historyId, taskType, duration);
            if (replacedAudioId is { } oldId && oldId != audioId)
            {
                await DeletePhysicalFilesAsync(oldId);
            }
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, $"音声メタデータの登録に失敗しました。ID: {audioId}");
            throw;
        }
    }

    public async Task DeleteAudioAsync(Guid audioId)
    {
        try
        {
            await audioPlaybackService.StopIfActiveAsync(audioId);
            await audioCacheService.DeleteAudioFileAsync(audioId);
            DeletePhysicalFileCore(audioId);
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, $"音声ファイルの削除処理中にエラーが発生しました。ID: {audioId}");
            throw;
        }
    }

    public async Task DeleteAllAudioAsync()
    {
        try
        {
            await audioPlaybackService.StopAsync();
            await audioCacheService.DeleteAllAudioFilesAsync();
            DeleteAllPhysicalFilesCore();
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "全音声ファイルのクリアに失敗しました。");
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
            var sourcePath = AudioPathHelper.FindAudioPath(audioId);
            if (sourcePath is null)
            {
                AppLog.Warning($"外部保存用のソースファイルが見つかりません。ID: {audioId}");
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
            AppLog.Error(ex, $"音声ファイルの外部保存に失敗しました。ID: {audioId}");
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
            int physicalDeletedCount = 0;

            var validDbIds = (await audioCacheService.GetValidAudioIdsAsync()).ToHashSet();
            var missingIds = validDbIds.Where(id => AudioPathHelper.FindAudioPath(id) is null).ToList();
            if (missingIds.Count > 0)
            {
                await audioCacheService.DeleteAudioFilesAsync(missingIds);
                validDbIds.ExceptWith(missingIds);
                AppLog.Information($"実体ファイルが存在しない音声DBレコードをクリーンアップしました: {missingIds.Count}件");
            }

            var cacheDir = AudioPathHelper.GetCacheDirectory();
            if (Directory.Exists(cacheDir))
            {
                foreach (var path in Directory.EnumerateFiles(cacheDir, "*" + AudioConstants.Paths.CacheExtension))
                {
                    var fileName = Path.GetFileNameWithoutExtension(path);
                    if (Guid.TryParse(fileName, out var fileGuid) && !validDbIds.Contains(fileGuid))
                    {
                        FileHelper.DeleteFileSafe(path);
                        physicalDeletedCount++;
                    }
                }
            }

            return physicalDeletedCount;
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "孤立音声ファイルのクリーンアップ中にエラーが発生しました。");
            return 0;
        }
    }

    public async Task DeletePhysicalFilesAsync(Guid audioId)
    {
        await audioPlaybackService.StopIfActiveAsync(audioId);
        DeletePhysicalFileCore(audioId);
    }

    public async Task DeleteAllPhysicalFilesAsync()
    {
        await audioPlaybackService.StopAsync();
        DeleteAllPhysicalFilesCore();
    }

    private static void DeletePhysicalFileCore(Guid audioId)
    {
        var filePath = AudioPathHelper.FindAudioPath(audioId);
        if (filePath is not null)
        {
            FileHelper.DeleteFileSafe(filePath);
        }
    }

    private static void DeleteAllPhysicalFilesCore()
    {
        var cacheDir = AudioPathHelper.GetCacheDirectory();
        if (Directory.Exists(cacheDir))
        {
            Directory.Delete(cacheDir, true);
            Directory.CreateDirectory(cacheDir);
        }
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

        // 表示用データモデルへのマッピングおよびファイルサイズ確認
        return [.. dbDtoList.Select(dto =>
        {
            var audioPath = AudioPathHelper.FindAudioPath(dto.AudioId);
            long? fileSize = audioPath is not null ? new FileInfo(audioPath).Length : null;

            return new DisplayAudioInfo
            {
                AudioInfo = new AudioCacheInfo(
                    dto.AudioId,
                    dto.CreatedAt,
                    fileSize,
                    dto.Duration
                ),
                HistoryId = dto.HistoryId,
                Title = dto.Title,
                Page = dto.Page,
                TaskType = dto.TaskType
            };
        })];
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
                AppLog.Debug("一時RAWディレクトリを初期クリーンアップしました。");
            }
            catch (Exception ex)
            {
                AppLog.Warning(ex, "一時RAWディレクトリのクリアに失敗しました。");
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
    }
}
