namespace AiTools.Services;

/// <summary>
/// ストレージ内訳のカテゴリ種別
/// </summary>
public enum StorageCategoryType
{
    AudioCache,
    Database,
    WavTemp,
    YouTubeAudioTemp,
    AppLogs,
    AppStorage,
    OtherCache
}

/// <summary>
/// カテゴリごとのストレージ使用量情報
/// </summary>
public record StorageUsageItem(
    StorageCategoryType Category,
    string Name,
    string Description,
    long Bytes,
    int FileCount,
    bool IsTemporary);

/// <summary>
/// アプリケーション全体のストレージ使用量レポート
/// </summary>
public record StorageUsageReport(
    long TotalBytes,
    long PermanentBytes,
    long TemporaryBytes,
    IReadOnlyList<StorageUsageItem> Items);

/// <summary>
/// アプリケーションが管理するストレージ使用量の集計およびキャッシュ削除サービス
/// </summary>
public interface IStorageUsageService
{
    /// <summary>
    /// ストレージ使用量内訳の非同期集計
    /// </summary>
    Task<StorageUsageReport> GetStorageUsageAsync();

    /// <summary>
    /// その他一時ファイルの削除
    /// </summary>
    Task ClearOtherCacheAsync();
}

/// <summary>
/// ストレージ使用量集計サービスの実装クラス
/// </summary>
public class StorageUsageService(ILogger<StorageUsageService> logger) : IStorageUsageService
{
    /// <summary>
    /// ストレージ使用量内訳の非同期集計
    /// </summary>
    public Task<StorageUsageReport> GetStorageUsageAsync()
    {
        return Task.Run(() =>
        {
            // カテゴリ別使用量の集計と降順ソート
            var items = new List<StorageUsageItem>
            {
                CreateItem(StorageCategoryType.AudioCache, "音声キャッシュ", "保存された音声ファイル",
                    MeasureDirectory(AudioPathHelper.GetCacheDirectory()), isTemporary: false),
                CreateItem(StorageCategoryType.Database, "データベース", "履歴や各種保存データ",
                    MeasureDatabaseFiles(), isTemporary: false),
                CreateItem(StorageCategoryType.WavTemp, "再生用一時ファイル", "音声再生用の一時キャッシュ",
                    MeasureDirectory(AudioPathHelper.GetWavTempDirectory()), isTemporary: true),
                CreateItem(StorageCategoryType.YouTubeAudioTemp, "YouTube一時音声", "取得した一時音声ファイル",
                    MeasureDirectory(AudioPathHelper.GetYouTubeAudioTempDirectory()), isTemporary: true),
                CreateItem(StorageCategoryType.AppLogs, "アプリログ", "アプリの動作ログファイル",
                    MeasureDirectory(LogSetup.GetLogDirectory()), isTemporary: false),
                CreateItem(StorageCategoryType.AppStorage, "設定・キャッシュ", "アプリ設定や各種状態データ",
                    MeasureDirectory(FileStorageService.GetStorageDirectory()), isTemporary: false),
                CreateItem(StorageCategoryType.OtherCache, "その他の一時ファイル", "作業用の一時ファイルなど",
                    MeasureOtherCache(), isTemporary: true),
            }
            .OrderByDescending(x => x.Bytes)
            .ToList();

            // 種別ごとの合計サイズ算出
            long permanentBytes = items.Where(x => !x.IsTemporary).Sum(x => x.Bytes);
            long temporaryBytes = items.Where(x => x.IsTemporary).Sum(x => x.Bytes);
            long totalBytes = permanentBytes + temporaryBytes;

            return new StorageUsageReport(totalBytes, permanentBytes, temporaryBytes, items);
        });
    }

    /// <summary>
    /// 集計結果からの使用量アイテム生成
    /// </summary>
    private static StorageUsageItem CreateItem(
        StorageCategoryType category,
        string name,
        string description,
        (long Bytes, int FileCount) stats,
        bool isTemporary) =>
        new(category, name, description, stats.Bytes, stats.FileCount, isTemporary);

    /// <summary>
    /// その他一時ファイルの削除
    /// </summary>
    public Task ClearOtherCacheAsync()
    {
        return Task.Run(() =>
        {
            // 一時RAWディレクトリの削除
            var rawTempDir = AudioPathHelper.GetRawTempDirectory();
            if (Directory.Exists(rawTempDir))
            {
                try
                {
                    Directory.Delete(rawTempDir, recursive: true);
                    logger.LogDebug("一時RAWディレクトリを削除しました: {Path}", rawTempDir);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "一時RAWディレクトリの削除に失敗しました: {Path}", rawTempDir);
                }
            }

            // キャッシュ直下ファイルの削除
            var cacheDir = FileSystem.CacheDirectory;
            if (!Directory.Exists(cacheDir))
            {
                return;
            }

            foreach (var file in Directory.EnumerateFiles(cacheDir))
            {
                FileHelper.DeleteFileSafe(file);
            }
        });
    }

    /// <summary>
    /// データベース関連ファイルの計測
    /// </summary>
    private static (long Bytes, int FileCount) MeasureDatabaseFiles()
    {
        return MeasureFiles(
            DatabaseConstants.GetRelatedFilePaths(FileSystem.AppDataDirectory)
                .Where(File.Exists)
                .Select(p => new FileInfo(p)));
    }

    /// <summary>
    /// その他キャッシュ領域の計測
    /// </summary>
    private static (long Bytes, int FileCount) MeasureOtherCache()
    {
        var (rawBytes, rawCount) = MeasureDirectory(AudioPathHelper.GetRawTempDirectory());
        var (topBytes, topCount) = MeasureDirectory(FileSystem.CacheDirectory, recursive: false);
        return (rawBytes + topBytes, rawCount + topCount);
    }

    /// <summary>
    /// 指定ディレクトリの使用量計測
    /// </summary>
    private static (long Bytes, int FileCount) MeasureDirectory(string path, bool recursive = true)
    {
        if (!Directory.Exists(path))
        {
            return (0, 0);
        }

        // 走査オプションの設定
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = recursive,
            IgnoreInaccessible = true
        };

        return MeasureFiles(new DirectoryInfo(path).EnumerateFiles("*", options));
    }

    /// <summary>
    /// ファイル群の合計サイズおよび件数の計測
    /// </summary>
    private static (long Bytes, int FileCount) MeasureFiles(IEnumerable<FileInfo> files)
    {
        long totalBytes = 0;
        int fileCount = 0;

        // 読み取り可能ファイルの集計
        foreach (var file in files)
        {
            try
            {
                totalBytes += file.Length;
                fileCount++;
            }
            catch
            {
                // アクセス不能時のスキップ
            }
        }

        return (totalBytes, fileCount);
    }
}