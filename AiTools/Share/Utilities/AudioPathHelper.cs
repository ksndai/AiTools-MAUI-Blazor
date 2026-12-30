namespace AiTools.Share.Utilities;

/// <summary>
/// 音声ファイルのパス管理および名称生成の補助機能
/// </summary>
public static class AudioPathHelper
{
    /// <summary>
    /// 識別子に基づいた音声ファイルの存在確認
    /// </summary>
    public static string? FindAudioPath(Guid? id)
    {
        if (id is null)
        {
            return null;
        }

        var path = GetAudioPath(id.Value);
        return File.Exists(path) && new FileInfo(path).Length > 0 ? path : null;
    }

    /// <summary>
    /// 識別子に基づいた音声ファイルのフルパスの生成
    /// </summary>
    public static string GetAudioPath(Guid id)
    {
        return Path.Combine(GetCacheDirectory(), $"{id}{AudioConstants.Paths.CacheExtension}");
    }

    /// <summary>
    /// 一時RAW PCMファイルのフルパス生成
    /// </summary>
    public static string GetRawPcmPath(string prefix, Guid id)
    {
        // ファイル名およびフルパスの構築
        var fileName = $"{prefix}{id}{AudioConstants.Paths.RawExtension}";
        return Path.Combine(GetRawTempDirectory(), fileName);
    }

    /// <summary>
    /// 音声ファイルのキャッシュ用ディレクトリパスの取得
    /// </summary>
    public static string GetCacheDirectory()
    {
        // キャッシュ用ディレクトリパスの構築
        return Path.Combine(FileSystem.AppDataDirectory, AudioConstants.Paths.CacheFolderName);
    }

    /// <summary>
    /// 一時RAW PCMファイル用フォルダパスの取得
    /// </summary>
    public static string GetRawTempDirectory()
    {
        // ディレクトリパスの構築
        return Path.Combine(FileSystem.CacheDirectory, AudioConstants.Paths.RawTempFolderName);
    }

    /// <summary>
    /// タスク種別を含んだ表示用名称の構築
    /// </summary>
    public static string GetDisplayName(TaskType taskType, string title)
    {
        // 表示用情報の取得およびフォーマット適用
        var (typeName, _) = TaskTypeDisplayHelper.GetDisplayInfo(taskType);
        return $"【{typeName}】{title}";
    }
}