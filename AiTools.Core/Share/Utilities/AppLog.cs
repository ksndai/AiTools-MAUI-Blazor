namespace AiTools.Core.Share.Utilities;

/// <summary>
/// アプリケーション全体で共通利用する静的ロガー。
/// 呼び出し元のファイル名とメソッド名を自動付与して Serilog へ出力する。
/// </summary>
public static partial class AppLog
{
    /// <summary>
    /// 指定されたログレベルが出力対象かどうかを判定する
    /// </summary>
    public static bool IsEnabled(LogEventLevel level) => Log.IsEnabled(level);

    /// <summary>
    /// Debug レベルのログを出力する
    /// </summary>
    public static void Debug(string message, [CallerMemberName] string caller = "", [CallerFilePath] string filePath = "")
        => Write(LogEventLevel.Debug, null, message, caller, filePath);

    /// <summary>
    /// 例外付きの Debug レベルのログを出力する
    /// </summary>
    public static void Debug(Exception? ex, string message, [CallerMemberName] string caller = "", [CallerFilePath] string filePath = "")
        => Write(LogEventLevel.Debug, ex, message, caller, filePath);

    /// <summary>
    /// Information レベルのログを出力する
    /// </summary>
    public static void Information(string message, [CallerMemberName] string caller = "", [CallerFilePath] string filePath = "")
        => Write(LogEventLevel.Information, null, message, caller, filePath);

    /// <summary>
    /// 例外付きの Information レベルのログを出力する
    /// </summary>
    public static void Information(Exception? ex, string message, [CallerMemberName] string caller = "", [CallerFilePath] string filePath = "")
        => Write(LogEventLevel.Information, ex, message, caller, filePath);

    /// <summary>
    /// Warning レベルのログを出力する
    /// </summary>
    public static void Warning(string message, [CallerMemberName] string caller = "", [CallerFilePath] string filePath = "")
        => Write(LogEventLevel.Warning, null, message, caller, filePath);

    /// <summary>
    /// 例外付きの Warning レベルのログを出力する
    /// </summary>
    public static void Warning(Exception? ex, string message, [CallerMemberName] string caller = "", [CallerFilePath] string filePath = "")
        => Write(LogEventLevel.Warning, ex, message, caller, filePath);

    /// <summary>
    /// Error レベルのログを出力する
    /// </summary>
    public static void Error(string message, [CallerMemberName] string caller = "", [CallerFilePath] string filePath = "")
        => Write(LogEventLevel.Error, null, message, caller, filePath);

    /// <summary>
    /// 例外付きの Error レベルのログを出力する
    /// </summary>
    public static void Error(Exception? ex, string message, [CallerMemberName] string caller = "", [CallerFilePath] string filePath = "")
        => Write(LogEventLevel.Error, ex, message, caller, filePath);

    /// <summary>
    /// Fatal レベルのログを出力する
    /// </summary>
    public static void Fatal(string message, [CallerMemberName] string caller = "", [CallerFilePath] string filePath = "")
        => Write(LogEventLevel.Fatal, null, message, caller, filePath);

    /// <summary>
    /// 例外付きの Fatal レベルのログを出力する
    /// </summary>
    public static void Fatal(Exception? ex, string message, [CallerMemberName] string caller = "", [CallerFilePath] string filePath = "")
        => Write(LogEventLevel.Fatal, ex, message, caller, filePath);

    private static void Write(LogEventLevel level, Exception? ex, string message, string caller, string filePath)
    {
        if (!Log.IsEnabled(level))
        {
            return;
        }

        var source = FormatSource(filePath, caller);
        Log.Write(level, ex, "{Message}", AppendSourceToFirstLine(message, source));
    }

    /// <summary>
    /// メッセージの1行目末尾に呼び出し元ソース名を付与する
    /// </summary>
    internal static string AppendSourceToFirstLine(string message, string source)
    {
        if (string.IsNullOrEmpty(source))
        {
            return message;
        }

        var firstNewLineIndex = message.AsSpan().IndexOfAny('\r', '\n');
        var firstLineLength = firstNewLineIndex < 0 ? message.Length : firstNewLineIndex;
        var suffix = firstLineLength > 0 ? $" - [{source}]" : $"[{source}]";

        return firstNewLineIndex < 0
            ? $"{message}{suffix}"
            : $"{message[..firstNewLineIndex]}{suffix}{message[firstNewLineIndex..]}";
    }

    /// <summary>
    /// コンパイル時ファイルパスから最初のドットより前のファイル名（クラス名相当）を抽出する正規表現
    /// </summary>
    [GeneratedRegex(@"(?:^|[/\\])([^/\\.]+)[^/\\]*$")]
    private static partial Regex SourceFileNameRegex();

    /// <summary>
    /// コンパイル時ファイルパスと呼び出し元メソッド名から出力用ソース名を組み立てる
    /// </summary>
    internal static string FormatSource(string filePath, string caller)
    {
        var fileName = SourceFileNameRegex().Match(filePath).Groups[1].Value;
        return $"{fileName}.{caller}".Trim('.');
    }
}
