namespace AiTools.Platforms.Windows.Services;

/// <summary>
/// Windowsプラットフォームにおけるシステムログ取得機能の提供
/// </summary>
public class PlatformLogService(ISettingsService settingsService) : IPlatformLogService
{
    /// <summary>
    /// Applicationイベントログからのログ情報の取得
    /// </summary>
    public async Task<string> GetDeviceSystemLogAsync(int lineCount, AppLogLevel? minLevel = null)
    {
        var effectiveLevel = minLevel ?? settingsService.GetCurrentSettings().Logging.MinimumLevel.ToAppLogLevel();

        var targetTypes = new List<EventLogEntryType>();

        switch (effectiveLevel)
        {
            case AppLogLevel.Verbose:
            case AppLogLevel.Debug:
            case AppLogLevel.Information:
                targetTypes.Add(EventLogEntryType.Information);
                targetTypes.Add(EventLogEntryType.Warning);
                targetTypes.Add(EventLogEntryType.Error);
                targetTypes.Add(EventLogEntryType.FailureAudit);
                targetTypes.Add(EventLogEntryType.SuccessAudit);
                break;
            case AppLogLevel.Warning:
                targetTypes.Add(EventLogEntryType.Warning);
                targetTypes.Add(EventLogEntryType.Error);
                break;
            case AppLogLevel.Error:
            case AppLogLevel.Fatal:
                targetTypes.Add(EventLogEntryType.Error);
                break;
            default:
                targetTypes.Add(EventLogEntryType.Warning);
                targetTypes.Add(EventLogEntryType.Error);
                break;
        }

        return await Task.Run(() =>
        {
            var log = new StringBuilder();
            var logEntries = new List<string>();

            try
            {
                using var eventLog = new EventLog("Application");
                var entries = eventLog.Entries;
                int totalCount = entries.Count;

                int foundCount = 0;
                for (int i = totalCount - 1; i >= 0; i--)
                {
                    if (foundCount >= lineCount)
                    {
                        break;
                    }

                    EventLogEntry entry = entries[i];

                    if (targetTypes.Contains(entry.EntryType))
                    {
                        var time = entry.TimeGenerated.ToLogString();
                        var level = entry.EntryType.ToString();
                        var source = entry.Source;
                        var message = entry.Message?.Replace("\r\n", " ").Trim() ?? string.Empty;

                        logEntries.Add($"{time} [{level}] Source: {source} Message: {message}");
                        foundCount++;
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