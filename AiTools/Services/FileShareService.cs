namespace AiTools.Services;

/// <summary>
/// ファイルの外部共有機能を提供するインターフェース
/// </summary>
public interface IFileShareService
{
    /// <summary>
    /// 指定されたファイルをOSの共有シート経由で共有
    /// </summary>
    Task<bool> ShareFileAsync(string filePath, string title, string contentType);
}

/// <summary>
/// ファイルの外部共有サービスの実装クラス
/// </summary>
public class FileShareService(
    IShare share,
    ILogger<FileShareService> logger) : IFileShareService
{
    /// <summary>
    /// 指定されたファイルをOSの共有シート経由で共有
    /// </summary>
    public async Task<bool> ShareFileAsync(string filePath, string title, string contentType)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            logger.LogWarning("共有対象のファイルが存在しません: {FilePath}", filePath);
            return false;
        }

        try
        {
            await share.RequestAsync(new ShareFileRequest
            {
                Title = title,
                File = new ShareFile(filePath, contentType)
            });

            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "ファイルの共有中にエラーが発生しました。Path: {FilePath}", filePath);
            return false;
        }
    }
}