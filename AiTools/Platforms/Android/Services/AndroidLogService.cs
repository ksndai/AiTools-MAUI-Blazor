namespace AiTools.Platforms.Android.Services;

/// <summary>
/// Androidプラットフォームにおけるシステムログの取得管理
/// </summary>
public partial class PlatformLogService(ISettingsService settingsService) : IPlatformLogService
{
    /// <summary>
    /// 指定されたレベルおよび行数に基づいたシステムログの収集
    /// </summary>
    public async Task<string> GetDeviceSystemLogAsync(int lineCount)
    {
        var effectiveLevel = settingsService.GetCurrentSettings().Logging.MinimumLevel;

        // ログレベルに応じた優先度識別子の変換
        string levelChar = effectiveLevel switch
        {
            LogEventLevel.Verbose => "V",
            LogEventLevel.Debug => "D",
            LogEventLevel.Information => "I",
            LogEventLevel.Warning => "W",
            LogEventLevel.Error => "E",
            LogEventLevel.Fatal => "F",
            _ => "W"
        };

        var log = new StringBuilder();
        try
        {
            // 実行時環境の検証
            var runtime = Java.Lang.Runtime.GetRuntime();
            if (runtime is null)
            {
                return string.Empty;
            }

            // 外部コマンドによるログデータの出力要求
            using var process = runtime.Exec(
            [
                "logcat",
                "-d",
                "-t",
                lineCount.ToString(CultureInfo.InvariantCulture),
                "-v",
                "year",
                $"*:{levelChar}"
            ]);
            var inputStream = process?.InputStream;
            if (inputStream is null)
            {
                return string.Empty;
            }

            // 出力ストリームからのログ行の読み取り
            using var reader = new Java.IO.BufferedReader(new Java.IO.InputStreamReader(inputStream));
            while (await reader.ReadLineAsync() is string line)
            {
                log.AppendLine(FormatLogLine(line));
            }
            process?.WaitFor();
        }
        catch (Exception ex)
        {
            // 取得失敗時におけるエラー情報の記録
            log.AppendLine($"[Error] Androidログ取得失敗:\n{ex}");
        }

        return log.ToString();
    }

    private static readonly string[] DateFormats = ["yyyy-MM-dd"];
    private static readonly string[] TimeFormats = ["HH:mm:ss.FFFFFFF", "HH:mm:ss"];

    [GeneratedRegex(@"^(?<date>\d{4}-\d{2}-\d{2})\s+(?<time>\d{2}:\d{2}:\d{2}(?:\.\d+)?)(?<rest>.*)$")]
    private static partial Regex LogcatYearTimestampRegex { get; }

    /// <summary>
    /// 日付をフォーマット
    /// </summary>
    private static string FormatLogLine(string line)
    {
        var match = LogcatYearTimestampRegex.Match(line);
        if (!match.Success)
        {
            return line;
        }

        var dateText = match.Groups["date"].Value;
        var timeText = match.Groups["time"].Value;
        var rest = match.Groups["rest"].Value;

        if (!DateOnly.TryParseExact(
                dateText,
                DateFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate) ||
            !TimeOnly.TryParseExact(
                timeText,
                TimeFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedTime))
        {
            return line;
        }

        var dateTime = parsedDate.ToDateTime(parsedTime);
        var formatted = dateTime.ToLogString();
        return $"{formatted}{rest}";
    }
}