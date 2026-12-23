namespace AiTools.Share.Utilities;

/// <summary>
/// ファイル操作に関連する補助機能の提供
/// </summary>
public static class FileHelper
{
    /// <summary>
    /// ダウンロード時に表示する音声ファイル名の生成
    /// </summary>
    public static string GetDisplayAudioFileName(string text)
    {
        // ファイル名として無効な文字の除去
        var invalidChars = Path.GetInvalidFileNameChars();
        var safeFileName = string.Concat(text.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));

        // 文字列が空になった場合の代替名の設定
        if (string.IsNullOrWhiteSpace(safeFileName))
        {
            safeFileName = "audio_download";
        }

        // 表示用の文字列短縮処理の実行
        var shortFileName = DisplayTextHelper.GetDisplayShortText(safeFileName);

        // 拡張子の付与によるファイル名の構築
        return $"{shortFileName}{AudioConstants.Paths.CacheExtension}";
    }

    /// <summary>
    /// プラットフォームに応じた初期ダウンロードパスの取得
    /// </summary>
    public static string? GetInitialDownloadPath()
    {
#if ANDROID
        return Android.OS.Environment.DirectoryDownloads;
#elif WINDOWS
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
#else
        return null;
#endif
    }

    /// <summary>
    /// 例外処理を伴う指定パスファイルの安全な削除
    /// </summary>
    public static void DeleteFileSafe(string? filePath)
    {
        // 無効なパスまたは存在しないファイルへの早期終了処理
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
        {
            return;
        }

        try
        {
            // 物理ファイルの削除
            File.Delete(filePath);
            Log.Debug("物理ファイルを削除しました: {Path}", filePath);
        }
        catch (Exception ex)
        {
            // 削除失敗のログ出力
            Log.Warning(ex, "物理ファイルの削除に失敗しました: {Path}", filePath);
        }
    }

    /// <summary>
    /// 一時ファイルへの非同期書き込み完了後に本番パスへ置換する原子的保存処理
    /// </summary>
    public static async Task WriteAtomicallyAsync(
        string destinationPath,
        Func<FileStream, Task> writeAction)
    {
        string tempPath = destinationPath + AudioConstants.Paths.TempExtension;
        try
        {
            await using (var stream = FileStreamFactory.CreateAsyncWriter(tempPath))
            {
                await writeAction(stream);
            }

            File.Move(tempPath, destinationPath, overwrite: true);
        }
        finally
        {
            DeleteFileSafe(tempPath);
        }
    }

    /// <summary>
    /// 一時ファイルへの同期書き込み完了後に本番パスへ置換する原子的保存処理
    /// </summary>
    public static void WriteAtomically(
        string destinationPath,
        Action<FileStream> writeAction)
    {
        string tempPath = destinationPath + AudioConstants.Paths.TempExtension;
        try
        {
            using (var stream = FileStreamFactory.CreateSyncWriter(tempPath))
            {
                writeAction(stream);
            }

            File.Move(tempPath, destinationPath, overwrite: true);
        }
        finally
        {
            DeleteFileSafe(tempPath);
        }
    }

    /// <summary>
    /// バイト単位から適切な単位（KB, MB等）への文字変換
    /// </summary>
    public static string FormatFileSize(long? bytes)
    {
        // 0以下の値に対する初期値返却
        if (bytes is null || bytes <= 0)
        {
            return "0 B";
        }

        // 変換用定数および単位の定義
        const int k = 1024;
        string[] sizes = ["B", "KB", "MB", "GB", "TB"];

        // 指数計算による単位の判定
        int i = (int)Math.Floor(Math.Log(bytes.Value) / Math.Log(k));
        // 指定単位への変換と丸め処理
        return $"{Math.Round(bytes.Value / Math.Pow(k, i), 2)} {sizes[i]}";
    }
}