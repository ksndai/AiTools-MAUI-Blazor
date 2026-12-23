namespace AiTools.Services;

/// <summary>
/// データ永続化の抽象化定義
/// </summary>
public interface IStorageService
{
    /// <summary>
    /// オブジェクトの永続化保存
    /// </summary>
    Task SaveAsync<T>(string key, T value, CancellationToken ct = default);

    /// <summary>
    /// キーに基づいたデータの取得試行
    /// </summary>
    Task<T?> LoadAsync<T>(string key, CancellationToken ct = default) where T : class;

    /// <summary>
    /// 特定のキーに紐づくデータの削除
    /// </summary>
    Task ClearAsync(string key, CancellationToken ct = default);
}

/// <summary>
/// ローカルファイルシステムを利用したデータ永続化の実装クラス
/// </summary>
public class FileStorageService(ILogger<FileStorageService> logger) : IStorageService
{
    /// <summary>
    /// ログ出力用インスタンス
    /// </summary>
    private readonly ILogger<FileStorageService> _logger = logger;

    /// <summary>
    /// キー単位の排他制御用リソース
    /// </summary>
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

    /// <summary>
    /// 保存先ディレクトリ名
    /// </summary>
    private const string DirectoryName = "storage";

    /// <summary>
    /// アプリケーション専用の保存ディレクトリパス
    /// </summary>
    private static string StorageDirectory => Path.Combine(FileSystem.AppDataDirectory, DirectoryName);

    /// <summary>
    /// 保存ディレクトリパスの取得
    /// </summary>
    public static string GetStorageDirectory() => StorageDirectory;

    /// <summary>
    /// 特定キーに対応する同期オブジェクトの取得
    /// </summary>
    private static SemaphoreSlim GetLock(string key) => _locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));

    /// <summary>
    /// ファイルシステムへのデータ書き込み処理
    /// </summary>
    public async Task SaveAsync<T>(string key, T value, CancellationToken ct = default)
    {
        // 同期オブジェクトの取得とロックの獲得
        var semaphore = GetLock(key);
        await semaphore.WaitAsync(ct);

        try
        {
            // 保存先ディレクトリの作成確認
            if (!Directory.Exists(StorageDirectory))
            {
                Directory.CreateDirectory(StorageDirectory);
            }

            // 保存先パスの決定
            var filePath = GetFilePath(key);

            // ストリームを介した非同期シリアライズの実行
            await FileHelper.WriteAtomicallyAsync(filePath, async stream =>
            {
                await JsonSerializer.SerializeAsync(stream, value, AppJsonSerializerOptions.Transfer, ct);
                await stream.FlushAsync(ct);
            });
        }
        catch (Exception ex)
        {
            // 異常発生時のログ出力と例外の再送出
            _logger.LogError(ex, "ファイルの保存に失敗しました。Key: {Key}", key);
            throw;
        }
        finally
        {
            // 同期オブジェクトの解放
            semaphore.Release();
        }
    }

    /// <summary>
    /// ファイルシステムからのデータ読み込みと復元処理
    /// </summary>
    public async Task<T?> LoadAsync<T>(string key, CancellationToken ct = default) where T : class
    {
        // 読み込み対象パスの決定
        var filePath = GetFilePath(key);

        // ファイル存在の事前確認
        if (!File.Exists(filePath))
        {
            return null;
        }

        // 同期オブジェクトの取得とロックの獲得
        var semaphore = GetLock(key);
        await semaphore.WaitAsync(ct);

        try
        {
            // 競合を考慮したファイル存在の再確認
            if (!File.Exists(filePath))
            {
                return null;
            }

            // ストリームを介した非同期デシリアライズの実行
            await using var stream = FileStreamFactory.CreateAsyncReader(filePath);
            return await JsonSerializer.DeserializeAsync<T>(stream, AppJsonSerializerOptions.Transfer, ct);
        }
        catch (Exception ex)
        {
            // 異常発生時のログ出力と失敗通知
            _logger.LogError(ex, "ファイルの読み込みに失敗しました。Key: {Key}", key);
            return null;
        }
        finally
        {
            // 同期オブジェクトの解放
            semaphore.Release();
        }
    }

    /// <summary>
    /// ストレージからの対象データの物理削除
    /// </summary>
    public async Task ClearAsync(string key, CancellationToken ct = default)
    {
        // 削除対象パスの決定
        var filePath = GetFilePath(key);

        // 同期オブジェクトの取得とロックの獲得
        var semaphore = GetLock(key);
        await semaphore.WaitAsync(ct);

        try
        {
            // バックグラウンドでのファイル削除処理
            FileHelper.DeleteFileSafe(filePath);
        }
        finally
        {
            // 同期オブジェクトの解放
            semaphore.Release();
        }
    }

    /// <summary>
    /// ファイル名として不適切な文字の置換とフルパスの構築
    /// </summary>
    private static string GetFilePath(string key)
    {
        // キー文字列の無害化処理
        var safeKey = string.Join("_", key.Split(Path.GetInvalidFileNameChars()));

        // 保存ディレクトリとファイル名の結合
        return Path.Combine(StorageDirectory, $"{safeKey}.json");
    }
}