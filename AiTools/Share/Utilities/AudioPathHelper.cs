namespace AiTools.Share.Utilities;

/// <summary>
/// 音声ファイルのパス管理および名称生成の補助機能
/// </summary>
public static class AudioPathHelper
{
    /// <summary>
    /// 識別子に基づき、WAV一時ファイルを優先し、なければOpusファイルのフルパスを取得
    /// </summary>
    public static string? FindPlayablePath(Guid? id)
    {
        if (id is null)
        {
            return null;
        }

        // WAV一時ファイルが存在すればWAVを優先
        var wavPath = FindWavPath(id.Value);
        if (wavPath is not null)
        {
            return wavPath;
        }

        // なければOpusファイルを探す
        return FindOpusPath(id);
    }

    /// <summary>
    /// 一時WAVファイルが存在すればそのパスを取得
    /// </summary>
    public static string? FindWavPath(Guid id)
    {
        var path = GetWavPath(id);
        return (File.Exists(path) && new FileInfo(path).Length > 0) ? path : null;
    }

    /// <summary>
    /// 識別子に基づいた音声ファイルの存在確認
    /// </summary>
    public static string? FindOpusPath(Guid? id)
    {
        if (id is null)
        {
            return null;
        }

        var ttsPath = GetOpusPath(id.Value);
        if (File.Exists(ttsPath) && new FileInfo(ttsPath).Length > 0)
        {
            return ttsPath;
        }

        return null;
    }

    /// <summary>
    /// 識別子に基づいた音声ファイルのフルパスの生成
    /// </summary>
    public static string GetOpusPath(Guid id)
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
    /// 一時WAVファイルのフルパス生成
    /// </summary>
    public static string GetWavPath(Guid id)
    {
        // ファイル名およびフルパスの構築
        var fileName = $"{id}{AudioConstants.Paths.WavExtension}";
        return Path.Combine(GetWavTempDirectory(), fileName);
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
    /// 一時WAVファイル用キャッシュディレクトリパスの取得
    /// </summary>
    public static string GetWavTempDirectory()
    {
        // ディレクトリパスの構築
        return Path.Combine(FileSystem.CacheDirectory, AudioConstants.Paths.WavTempFolderName);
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
    /// 一時YouTube音声ファイル用フォルダパスの取得
    /// </summary>
    public static string GetYouTubeAudioTempDirectory()
    {
        return Path.Combine(FileSystem.CacheDirectory, AudioConstants.Paths.YouTubeAudioTempFolderName);
    }

    /// <summary>
    /// 履歴IDに紐づくYouTube音声ファイルのフルパス生成
    /// </summary>
    public static string GetYouTubeAudioPath(Guid historyId, string containerName)
    {
        var fileName = $"{historyId}.{containerName}";
        return Path.Combine(GetYouTubeAudioTempDirectory(), fileName);
    }

    /// <summary>
    /// 履歴IDに紐づくダウンロード中一時ファイルのフルパス生成
    /// </summary>
    public static string GetYouTubeAudioTempPath(Guid historyId)
    {
        var fileName = $"{historyId}_{Guid.NewGuid()}{AudioConstants.Paths.TempExtension}";
        return Path.Combine(GetYouTubeAudioTempDirectory(), fileName);
    }

    /// <summary>
    /// 履歴IDに紐づくキャッシュ済みYouTube音声ファイルとMIMEタイプの検索
    /// </summary>
    public static (string FilePath, string MimeType)? FindYouTubeAudio(Guid historyId)
    {
        var dir = GetYouTubeAudioTempDirectory();
        if (!Directory.Exists(dir))
        {
            return null;
        }

        var filePath = Directory.EnumerateFiles(dir, $"{historyId}.*")
            .FirstOrDefault(path => new FileInfo(path).Length > 0);

        if (filePath is null)
        {
            return null;
        }

        var ext = Path.GetExtension(filePath).TrimStart('.');
        return string.IsNullOrEmpty(ext) ? null : (filePath, $"audio/{ext}");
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