namespace AiTools.Services;

public interface IPlatformLogService
{
    /// <summary>
    /// OS固有のログを取得する
    /// </summary>
    Task<string> GetDeviceSystemLogAsync(int lineCount, AppLogLevel? minLevel = null);
}

public enum AppLogLevel
{
    Verbose,    // すべて (Android: V)
    Debug,      // デバッグ (Android: D)
    Information, // 情報 (Android: I, Windows: Information)
    Warning,    // 警告 (Android: W, Windows: Warning)
    Error,      // エラー (Android: E, Windows: Error)
    Fatal       // 致命的 (Android: F)
}

/// <summary>
/// ログレベルの相互変換を行う拡張メソッド
/// </summary>
public static class AppLogLevelExtensions
{
    /// <summary>
    /// SerilogのLogEventLevelからAppLogLevelへの明示的な変換処理
    /// </summary>
    public static AppLogLevel ToAppLogLevel(this LogEventLevel level)
    {
        return level switch
        {
            LogEventLevel.Verbose => AppLogLevel.Verbose,
            LogEventLevel.Debug => AppLogLevel.Debug,
            LogEventLevel.Information => AppLogLevel.Information,
            LogEventLevel.Warning => AppLogLevel.Warning,
            LogEventLevel.Error => AppLogLevel.Error,
            LogEventLevel.Fatal => AppLogLevel.Fatal,
            _ => throw new ArgumentException("未対応のログレベルです。")
        };
    }
}