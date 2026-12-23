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
    /// クラッシュログのファイル名
    /// </summary>
    public const string CrashLogName = "last_native_crash.txt";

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
/// HTTP送受信ボディのキャプチャ用コンテナ
/// </summary>
public class HttpBodyCapture
{
    /// <summary>
    /// 整形済みリクエストJSON
    /// </summary>
    public string? RequestBody { get; set; }

    /// <summary>
    /// 整形済みレスポンスJSON
    /// </summary>
    public string? ResponseBody { get; set; }
}

/// <summary>
/// HTTP通信オプション用キーの定義
/// </summary>
public static class HttpOptionsKeys
{
    /// <summary>
    /// 404エラーログ出力抑制フラグ用のキー
    /// </summary>
    public static readonly HttpRequestOptionsKey<bool> Suppress404ErrorLog = new("Suppress404ErrorLog");

    /// <summary>
    /// 送受信本文のログ出力スキップフラグ用のキー
    /// </summary>
    public static readonly HttpRequestOptionsKey<bool> SkipBodyLogging = new("SkipBodyLogging");

    /// <summary>
    /// HTTP送受信本文のキャプチャ用のキー
    /// </summary>
    public static readonly HttpRequestOptionsKey<HttpBodyCapture> BodyCapture = new("BodyCapture");
}

/// <summary>
/// gRPCメタデータ用キーの定義
/// </summary>
public static class GrpcMetadataKeys
{
    /// <summary>
    /// 送受信本文のログ出力スキップフラグ用のヘッダー名
    /// </summary>
    public const string SkipBodyLogging = "x-skip-body-logging";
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
    /// シークレット履歴保存用のJSONキー
    /// </summary>
    public const string SecretHistoriesJsonKey = "SecretHistories";

    /// <summary>
    /// 履歴キーの接頭辞
    /// </summary>
    public const string HistoryKeyPrefix = "Hist_";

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
/// デバッグおよびテスト機能の一元管理用定数
/// </summary>
public static class DebugConstants
{
    /// <summary>
    /// デバッグ構成（DEBUG）かどうかの判定結果
    /// </summary>
    public static bool IsDebugBuild =>
#if DEBUG
        true;
#else
        false;
#endif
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
