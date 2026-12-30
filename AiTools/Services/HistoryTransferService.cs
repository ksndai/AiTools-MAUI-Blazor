namespace AiTools.Services;

/// <summary>
/// 履歴データベースおよび音声キャッシュの丸ごとバックアップ・復元インターフェース
/// </summary>
public interface IHistoryTransferService
{
    /// <summary>
    /// 履歴データのZIP形式エクスポート
    /// </summary>
    Task<HistoryExportResult> ExportHistoryAsync(bool includeAudio);

    /// <summary>
    /// 履歴データの共有処理
    /// </summary>
    Task<bool> ShareHistoryAsync(bool includeAudio);

    /// <summary>
    /// ZIPバックアップからの履歴データ丸ごと復元（既存の履歴・音声は上書き）
    /// </summary>
    Task<int> RestoreHistoryFromZipAsync(Stream zipStream);
}

/// <summary>
/// SQLite データベースおよび音声フォルダの丸ごとバックアップ・復元実装クラス
/// </summary>
public class HistoryTransferService(
    IDbContextFactory<AppDbContext> dbFactory,
    IDatabaseLockService databaseLockService,
    IHistoryService historyService,
    IAudioFileManager audioFileManager,
    IAudioPlaybackService audioPlaybackService,
    IWorkflowManagerService workflowManagerService,
    IFileSaver fileSaver,
    IFileShareService fileShareService) : IHistoryTransferService
{
    /// <summary>
    /// アーカイブ内の音声格納フォルダ名
    /// </summary>
    private const string ExportAudioFolderName = "audio";

    /// <summary>
    /// SQLite スナップショットと音声ファイルを含む一時ZIPアーカイブの作成
    /// </summary>
    private async Task<string?> CreateHistoryZipArchiveAsync(bool includeAudio)
    {
        if (await historyService.GetHistoryCountAsync() == 0)
        {
            return null;
        }

        var tempDbPath = Path.Combine(FileSystem.CacheDirectory, $"backup_{Guid.NewGuid()}.db3");
        var fileName = TransferFileConstants.GetHistoryExportFileName(DateTime.Now.ToFileNameString());
        var tempZipPath = Path.Combine(FileSystem.CacheDirectory, fileName);

        try
        {
            // ロック下で整合性のあるSQLite単一スナップショットを作成
            await databaseLockService.ExecuteLockedAsync(async () =>
            {
                await using var dbContext = await dbFactory.CreateDbContextAsync();
                await DatabaseBackupHelper.CreateSnapshotAsync(dbContext, tempDbPath);
            });

            // ZIPアーカイブの生成
            await using var fileStream = FileStreamFactory.CreateAsyncWriter(tempZipPath);
            await using var archive = await ZipArchiveFactory.CreateAsync(fileStream, ZipArchiveMode.Create);

            // SQLite DB本体の格納
            var dbEntry = archive.CreateEntry(DatabaseConstants.FileName, CompressionLevel.Optimal);
            using (var entryStream = dbEntry.Open())
            await using (var dbStream = FileStreamFactory.CreateAsyncReader(tempDbPath))
            {
                await dbStream.CopyToAsync(entryStream);
            }

            // 音声キャッシュファイルの格納
            if (includeAudio)
            {
                var cacheDir = AudioPathHelper.GetCacheDirectory();
                if (Directory.Exists(cacheDir))
                {
                    foreach (var audioPath in Directory.EnumerateFiles(cacheDir, "*" + AudioConstants.Paths.CacheExtension))
                    {
                        var audioEntryPath = $"{ExportAudioFolderName}/{Path.GetFileName(audioPath)}";
                        var audioEntry = archive.CreateEntry(audioEntryPath, CompressionLevel.NoCompression);
                        using var entryStream = audioEntry.Open();
                        await using var audioStream = FileStreamFactory.CreateAsyncReader(audioPath);
                        await audioStream.CopyToAsync(entryStream);
                    }
                }
            }

            return tempZipPath;
        }
        catch
        {
            FileHelper.DeleteFileSafe(tempZipPath);
            throw;
        }
        finally
        {
            FileHelper.DeleteFileSafe(tempDbPath);
        }
    }

    /// <summary>
    /// 履歴データのZIP形式エクスポート
    /// </summary>
    public async Task<HistoryExportResult> ExportHistoryAsync(bool includeAudio)
    {
        var zipPath = await CreateHistoryZipArchiveAsync(includeAudio);
        if (string.IsNullOrEmpty(zipPath))
        {
            return HistoryExportResult.Empty;
        }

        try
        {
            await using var stream = FileStreamFactory.CreateAsyncReader(zipPath);
            var fileName = Path.GetFileName(zipPath);
            var result = await fileSaver.SaveToDownloadsAsync(fileName, stream);

            if (result.IsSuccessful)
            {
                AppLog.Information($"履歴バックアップをエクスポートしました (音声含む: {includeAudio})");
                return HistoryExportResult.Success;
            }

            return HistoryExportResult.Cancelled;
        }
        finally
        {
            FileHelper.DeleteFileSafe(zipPath);
        }
    }

    /// <summary>
    /// 履歴データの共有処理
    /// </summary>
    public async Task<bool> ShareHistoryAsync(bool includeAudio)
    {
        var zipPath = await CreateHistoryZipArchiveAsync(includeAudio);
        if (string.IsNullOrEmpty(zipPath))
        {
            return false;
        }

        var shared = await fileShareService.ShareFileAsync(zipPath, "履歴の共有", "application/zip");
        if (shared)
        {
            AppLog.Information($"履歴バックアップを共有しました (音声含む: {includeAudio})");
        }
        return shared;
    }

    /// <summary>
    /// ZIPバックアップからの履歴データ丸ごと復元（既存の履歴・音声は上書き）
    /// </summary>
    public async Task<int> RestoreHistoryFromZipAsync(Stream zipStream)
    {
        string? tempZipPath = null;
        var tempWorkDir = Path.Combine(FileSystem.CacheDirectory, $"restore_{Guid.NewGuid()}");

        try
        {
            Directory.CreateDirectory(tempWorkDir);
            var extractedDbPath = Path.Combine(tempWorkDir, DatabaseConstants.FileName);
            var extractedAudioDir = Path.Combine(tempWorkDir, ExportAudioFolderName);

            if (!zipStream.CanSeek)
            {
                // ZipArchive の読み込みにはシーク可能なストリームが必要なため、非シークストリームのみ一時ファイルへ退避
                tempZipPath = Path.Combine(
                    FileSystem.CacheDirectory,
                    TransferFileConstants.GetHistoryImportTempFileName(Guid.NewGuid()));
                await using var tempWriteStream = FileStreamFactory.CreateAsyncWriter(tempZipPath);
                await zipStream.CopyToAsync(tempWriteStream);
            }

            // 呼び出し元の zipStream は閉じず、自前の一時読み込みストリームのみ確実に解放
            await using (var tempReadStream = tempZipPath is not null
                ? FileStreamFactory.CreateAsyncReader(tempZipPath)
                : null)
            await using (var archive = await ZipArchiveFactory.CreateAsync(
                tempReadStream ?? zipStream,
                ZipArchiveMode.Read,
                leaveOpen: true))
            {
                var dbEntry = archive.GetEntry(DatabaseConstants.FileName)
                    ?? throw new InvalidOperationException("バックアップ内に履歴データベースファイルが見つかりません。");

                await using (var outStream = FileStreamFactory.CreateAsyncWriter(extractedDbPath))
                using (var entryStream = dbEntry.Open())
                {
                    await entryStream.CopyToAsync(outStream);
                }

                // 既存データに触れる前にバックアップDBの妥当性を検証
                HashSet<string> knownMigrations;
                await using (var tempContext = await dbFactory.CreateDbContextAsync())
                {
                    knownMigrations = tempContext.Database.GetMigrations().ToHashSet(StringComparer.Ordinal);
                }
                await DatabaseBackupHelper.ValidateBackupDatabaseAsync(extractedDbPath, knownMigrations);

                // 同梱音声ファイルは GUID.m4a のみ受け入れてパストラバーサルを防止
                string audioFolderPrefix = $"{ExportAudioFolderName}/";
                Directory.CreateDirectory(extractedAudioDir);
                foreach (var entry in archive.Entries.Where(e =>
                    e.FullName.StartsWith(audioFolderPrefix, StringComparison.OrdinalIgnoreCase) &&
                    e.Name.EndsWith(AudioConstants.Paths.CacheExtension, StringComparison.OrdinalIgnoreCase)))
                {
                    var fileNameWithoutExt = Path.GetFileNameWithoutExtension(entry.Name);
                    if (!Guid.TryParse(fileNameWithoutExt, out var audioId))
                    {
                        continue;
                    }

                    var destAudioPath = Path.Combine(extractedAudioDir, $"{audioId}{AudioConstants.Paths.CacheExtension}");
                    await using var outStream = FileStreamFactory.CreateAsyncWriter(destAudioPath);
                    using var entryStream = entry.Open();
                    await entryStream.CopyToAsync(outStream);
                }
            }

            // 展開後は不要なため、後続処理のストレージ消費を抑える目的で即時削除
            FileHelper.DeleteFileSafe(tempZipPath);
            tempZipPath = null;

            workflowManagerService.CancelAllWorkflows();
            await audioPlaybackService.StopAsync();

            // 置換からマイグレーション・PRAGMA適用まで単一ロック内で完結させ、他処理の割り込みを防止
            await databaseLockService.ExecuteLockedAsync(async () =>
            {
                // 既存DBは破棄するためチェックポイント不要。物理ハンドル解放のためプールのみクリア
                SqliteConnection.ClearAllPools();

                // -wal/-shm が残留したまま上書きするとDB破損するため、削除失敗時は例外で中断
                foreach (var path in DatabaseConstants.GetRelatedFilePaths(FileSystem.AppDataDirectory))
                {
                    File.Delete(path);
                }

                var targetDbPath = Path.Combine(FileSystem.AppDataDirectory, DatabaseConstants.FileName);
                File.Move(extractedDbPath, targetDbPath, overwrite: true);

                var cacheDir = AudioPathHelper.GetCacheDirectory();
                if (Directory.Exists(cacheDir))
                {
                    Directory.Delete(cacheDir, true);
                }
                Directory.CreateDirectory(cacheDir);

                if (Directory.Exists(extractedAudioDir))
                {
                    foreach (var srcAudioPath in Directory.EnumerateFiles(extractedAudioDir, "*" + AudioConstants.Paths.CacheExtension))
                    {
                        var destAudioPath = Path.Combine(cacheDir, Path.GetFileName(srcAudioPath));
                        File.Move(srcAudioPath, destAudioPath, overwrite: true);
                    }
                }

                await using var dbContext = await dbFactory.CreateDbContextAsync();
                await dbContext.Database.MigrateAsync();
                await SqlitePragmas.ApplyStartupAsync(dbContext);
            });

            // 未同梱のAudioCacheレコードを自動整理しDBと物理ファイルの整合を取る
            await audioFileManager.CleanupOrphanedAudioAsync();

            int restoredCount = await historyService.GetHistoryCountAsync();
            AppLog.Information($"履歴バックアップを復元しました: {restoredCount}件");
            return restoredCount;
        }
        finally
        {
            FileHelper.DeleteFileSafe(tempZipPath);
            if (Directory.Exists(tempWorkDir))
            {
                try
                {
                    Directory.Delete(tempWorkDir, recursive: true);
                }
                catch (Exception ex)
                {
                    AppLog.Warning(ex, $"復元用一時ディレクトリの削除に失敗しました: {tempWorkDir}");
                }
            }
        }
    }
}

/// <summary>
/// 履歴エクスポートの処理結果
/// </summary>
public enum HistoryExportResult
{
    Success,
    Cancelled,
    Empty
}
