using System.Diagnostics.Eventing.Reader;

namespace AiTools.Platforms.Windows.Services;

/// <summary>
/// Windowsプラットフォームにおけるシステムログ取得機能の提供
/// </summary>
public class PlatformLogService(ISettingsService settingsService) : IPlatformLogService
{
    /// <summary>
    /// Applicationイベントログからのログ情報の取得
    /// </summary>
    public async Task<string> GetDeviceSystemLogAsync(int lineCount)
    {
        var effectiveLevel = settingsService.GetCurrentSettings().Logging.MinimumLevel;

        string queryString = effectiveLevel switch
        {
            LogEventLevel.Verbose or LogEventLevel.Debug or LogEventLevel.Information => "*",
            LogEventLevel.Error or LogEventLevel.Fatal => "*[System[(Level=1 or Level=2)]]",
            _ => "*[System[(Level=1 or Level=2 or Level=3)]]"
        };

        return await Task.Run(() =>
        {
            var log = new StringBuilder();
            var logEntries = new List<string>(lineCount);

            try
            {
                var query = new EventLogQuery("Application", PathType.LogName, queryString)
                {
                    ReverseDirection = true
                };

                using var reader = new EventLogReader(query);
                while (logEntries.Count < lineCount && reader.ReadEvent() is { } record)
                {
                    using (record)
                    {
                        var time = record.TimeCreated?.ToLogString() ?? string.Empty;
                        var level = record.Level switch
                        {
                            1 => "Critical",
                            2 => "Error",
                            3 => "Warning",
                            4 or 0 => "Information",
                            5 => "Verbose",
                            _ => record.Level?.ToString() ?? "Unknown"
                        };
                        var source = record.ProviderName ?? string.Empty;
                        var message = record.FormatDescription()?.Replace("\r\n", " ").Trim() ?? string.Empty;

                        logEntries.Add($"{time} [{level}] Source: {source} Message: {message}");
                    }
                }

                logEntries.Reverse();
                foreach (var entry in logEntries)
                {
                    log.AppendLine(entry);
                }
            }
            catch (Exception ex)
            {
                log.AppendLine($"[Error] Windowsログ取得失敗:\n{ex}");
            }

            return log.ToString();
        });
    }
}
