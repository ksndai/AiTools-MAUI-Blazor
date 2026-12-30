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
public class FileStorageService : IStorageService
{
    /// <summary>
    /// 保存先ディレクトリ名
    /// </summary>
    private const string DirectoryName = "storage";

    /// <summary>
    /// アプリケーション専用の保存ディレクトリパス
    /// </summary>
    private static string StorageDirectory => Path.Combine(FileSystem.AppDataDirectory, DirectoryName);

    /// <summary>
    /// ファイルシステムへのデータ書き込み処理
    /// </summary>
    public async Task SaveAsync<T>(string key, T value, CancellationToken ct = default)
    {
        try
        {
            if (!Directory.Exists(StorageDirectory))
            {
                Directory.CreateDirectory(StorageDirectory);
            }

            var filePath = GetFilePath(key);

            await FileHelper.WriteAtomicallyAsync(filePath, async stream =>
            {
                await JsonSerializer.SerializeAsync(stream, value, AppJsonSerializerOptions.Transfer, ct);
                await stream.FlushAsync(ct);
            });
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, $"ファイルの保存に失敗しました。Key: {key}");
            throw;
        }
    }

    /// <summary>
    /// ファイルシステムからのデータ読み込みと復元処理
    /// </summary>
    public async Task<T?> LoadAsync<T>(string key, CancellationToken ct = default) where T : class
    {
        var filePath = GetFilePath(key);

        if (!File.Exists(filePath))
        {
            return null;
        }

        try
        {
            await using var stream = FileStreamFactory.CreateAsyncReader(filePath);
            return await JsonSerializer.DeserializeAsync<T>(stream, AppJsonSerializerOptions.Transfer, ct);
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, $"ファイルの読み込みに失敗しました。Key: {key}");
            return null;
        }
    }

    /// <summary>
    /// ストレージからの対象データの物理削除
    /// </summary>
    public Task ClearAsync(string key, CancellationToken ct = default)
    {
        FileHelper.DeleteFileSafe(GetFilePath(key));
        return Task.CompletedTask;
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