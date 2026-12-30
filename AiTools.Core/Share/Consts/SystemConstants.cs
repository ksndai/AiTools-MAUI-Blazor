namespace AiTools.Core.Share.Consts;

/// <summary>
/// ログ関連の定数管理
/// </summary>
public static class LogConstants
{
    /// <summary>
    /// ログ保存用フォルダー名
    /// </summary>
    public const string LogFolderName = "logs";

    /// <summary>
    /// ログファイル名のベース文字列
    /// </summary>
    public const string LogFileName = "AiTools_Log_.txt";

    /// <summary>
    /// ログファイル検索用のパターン文字列
    /// </summary>
    public const string LogFileSearchPattern = "AiTools_Log_*.txt";

    /// <summary>
    /// ログ表示時の既定行数
    /// </summary>
    public const int DefaultShowLineCount = 100;

    /// <summary>
    /// OSログエクスポート時の最大行数
    /// </summary>
    public const int OsLogExportLineCount = 10000;

    /// <summary>
    /// LLMログエクスポート時の最大件数
    /// </summary>
    public const int LlmLogExportCount = 2000;

    /// <summary>
    /// ログ日付フォーマット
    /// </summary>
    public const string LogDateTimeFormat = "yyyy-MM-dd HH:mm:ss.fff";
}

/// <summary>
/// HTTPヘッダー用キーの定義
/// </summary>
public static class HttpHeaderKeys
{
    /// <summary>
    /// Google API用の認証キーヘッダー
    /// </summary>
    public const string XGoogApiKey = "x-goog-api-key";
}

/// <summary>
/// 各種サービス連携用シークレットキーと設定
/// </summary>
public static class SecretKeys
{
    /// <summary>
    /// GeminiのAPIキー
    /// </summary>
    public const string GeminiApiKey = "GeminiApiKey";

    /// <summary>
    /// OpenRouterのAPIキー
    /// </summary>
    public const string OpenRouterApiKey = "OpenRouterApiKey";

    /// <summary>
    /// YouTubeのAPIキー
    /// </summary>
    public const string YouTubeApiKey = "YouTubeApiKey";

    /// <summary>
    /// Google CloudのAPIキー
    /// </summary>
    public const string GoogleCloudApiKey = "GoogleCloudApiKey";
}

/// <summary>
/// アプリケーション設定用定数の管理
/// </summary>
public static class SettingsConstants
{
    /// <summary>
    /// クライアントのUser-Agent文字列定数
    /// </summary>
    public const string DefaultUserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/149.0.0.0 Safari/537.36";

    /// <summary>
    /// 履歴キーの接頭辞
    /// </summary>
    public const string HistoryKeyPrefix = "Hist_";

    /// <summary>
    /// コメント考察・ポッドキャスト生成に必要な最小コメント数
    /// </summary>
    public const int MinimumRequiredCommentCount = 10;

    /// <summary>
    /// 履歴保存用ストレージキーの取得
    /// </summary>
    public static string GetHistoryStorageKey(string? key)
    {
        return $"{HistoryKeyPrefix}{key}";
    }
}

/// <summary>
/// ログの分類定義
/// </summary>
public enum LogType
{
    App,
    Os,
    Llm
}

/// <summary>
/// 履歴の定数文字列
/// </summary>
public static class HistoryConstants
{
    /// <summary>
    /// 「無題の履歴」という定数文字列
    /// </summary>
    public const string UntitledHistory = "無題の履歴";
}

/// <summary>
/// データベース関連の定数管理
/// </summary>
public static class DatabaseConstants
{
    /// <summary>
    /// SQLiteデータベースファイル名
    /// </summary>
    public const string FileName = "appdata.db3";

    /// <summary>
    /// データベース本体および関連ファイル名の一覧
    /// </summary>
    public static readonly IReadOnlyList<string> RelatedFileNames =
    [
        FileName,
        $"{FileName}-wal",
        $"{FileName}-shm",
    ];

    /// <summary>
    /// 指定ディレクトリにおけるデータベース関連ファイルのフルパス一覧を取得
    /// </summary>
    public static IEnumerable<string> GetRelatedFilePaths(string directory) =>
        RelatedFileNames.Select(fileName => Path.Combine(directory, fileName));
}

/// <summary>
/// エクスポート・共有・インポート用ファイル名の定数管理
/// </summary>
public static class TransferFileConstants
{
    /// <summary>
    /// 設定エクスポートファイル名の接頭辞
    /// </summary>
    public const string SettingsExportPrefix = "AiTools_Settings_";

    /// <summary>
    /// 履歴エクスポートファイル名の接頭辞
    /// </summary>
    public const string HistoryExportPrefix = "AiTools_History_";

    /// <summary>
    /// ログエクスポートファイル名の接頭辞
    /// </summary>
    public const string LogsExportPrefix = "AiTools_Logs_";

    /// <summary>
    /// 履歴インポート一時ファイル名の接頭辞
    /// </summary>
    public const string HistoryImportTempPrefix = "import_";

    /// <summary>
    /// JSONファイルの拡張子
    /// </summary>
    public const string JsonExtension = ".json";

    /// <summary>
    /// ZIPファイルの拡張子
    /// </summary>
    public const string ZipExtension = ".zip";

    /// <summary>
    /// 設定エクスポートファイル名の生成
    /// </summary>
    public static string GetSettingsExportFileName(string suffix) =>
        $"{SettingsExportPrefix}{suffix}{JsonExtension}";

    /// <summary>
    /// 履歴エクスポートファイル名の生成
    /// </summary>
    public static string GetHistoryExportFileName(string suffix) =>
        $"{HistoryExportPrefix}{suffix}{ZipExtension}";

    /// <summary>
    /// ログエクスポートファイル名の生成
    /// </summary>
    public static string GetLogsExportFileName(string suffix) =>
        $"{LogsExportPrefix}{suffix}{ZipExtension}";

    /// <summary>
    /// 履歴インポート一時ファイル名の生成
    /// </summary>
    public static string GetHistoryImportTempFileName(Guid id) =>
        $"{HistoryImportTempPrefix}{id}{ZipExtension}";
}
