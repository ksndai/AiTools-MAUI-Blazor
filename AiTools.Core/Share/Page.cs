namespace AiTools.Core.Share;

public static class AppRoutes
{
    /// <summary>
    /// メインページのルート
    /// </summary>
    public const string MainPage = "/";

    /// <summary>
    /// Yahooニュースページのルート
    /// </summary>
    public const string YahooPage = "/yahoo";

    /// <summary>
    /// Yahooニュース一覧ページのルート
    /// </summary>
    public const string YahooListPage = "/yahoo-list";

    /// <summary>
    /// YouTube動画ページのルート
    /// </summary>
    public const string YouTubePage = "/youtube";

    /// <summary>
    /// 音声生成ページのルート
    /// </summary>
    public const string SpeechPage = "/speech";

    /// <summary>
    /// 外部AI連携ページのルート
    /// </summary>
    public const string ExternalAiPage = "/external-ai";

    /// <summary>
    /// 設定ページのルート
    /// </summary>
    public const string SettingsPage = "/settings";

    /// <summary>
    /// 保存した音声再生ページのルート
    /// </summary>
    public const string AudioCachePage = "/audio-cache";

    /// <summary>
    /// 履歴一覧ページのルート
    /// </summary>
    public const string HistoryPage = "/history";

    /// <summary>
    /// ツールページのルート
    /// </summary>
    public const string ToolsPage = "/tools";

    /// <summary>
    /// enumとルートパスの対応を保持する辞書。
    /// </summary>
    public static readonly IReadOnlyDictionary<AppPage, string> AllRoutes = new Dictionary<AppPage, string>
    {
        { AppPage.Main, MainPage },
        { AppPage.Yahoo, YahooPage },
        { AppPage.YahooList, YahooListPage },
        { AppPage.YouTube, YouTubePage },
        { AppPage.Speech, SpeechPage },
        { AppPage.ExternalAi, ExternalAiPage },
        { AppPage.AudioCache, AudioCachePage },
        { AppPage.History, HistoryPage },
        { AppPage.Settings, SettingsPage },
        { AppPage.Tools, ToolsPage },
    };
}


/// <summary>
/// アプリケーション内の主要なページを定義する列挙型。
/// </summary>
public enum AppPage
{
    Main,
    Yahoo,
    YahooList,
    YouTube,
    Speech,
    ExternalAi,
    AudioCache,
    History,
    Settings,
    Tools,
}

/// <summary>
/// Page enumを便利に扱うための拡張メソッドを提供します。
/// </summary>
public static class PageExtensions
{
    /// <summary>
    /// Page enumから対応するルートパス文字列を取得します。
    /// </summary>
    public static string GetRoute(this AppPage page) => page switch
    {
        AppPage.Main => AppRoutes.MainPage,
        AppPage.Yahoo => AppRoutes.YahooPage,
        AppPage.YahooList => AppRoutes.YahooListPage,
        AppPage.YouTube => AppRoutes.YouTubePage,
        AppPage.Speech => AppRoutes.SpeechPage,
        AppPage.ExternalAi => AppRoutes.ExternalAiPage,
        AppPage.AudioCache => AppRoutes.AudioCachePage,
        AppPage.History => AppRoutes.HistoryPage,
        AppPage.Settings => AppRoutes.SettingsPage,
        AppPage.Tools => AppRoutes.ToolsPage,
        _ => throw new ArgumentOutOfRangeException(nameof(page), $"未定義のページです: {page}")
    };

    /// <summary>
    /// ルートパス文字列から対応するPage enumを取得します。
    /// </summary>
    public static AppPage FromRoute(string route)
    {
        return AppRoutes.AllRoutes.FirstOrDefault(kvp => kvp.Value == route).Key;
    }
}

/// <summary>
/// クエリパラメータで使用するキーの定数定義
/// </summary>
public static class QueryKeys
{
    public const string Id = "id";
    public const string Url = "url";
}