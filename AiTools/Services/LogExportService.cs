namespace AiTools.Services;

/// <summary>
/// ログデータのエクスポート機能を提供するインターフェース
/// </summary>
public interface ILogExportService
{
    /// <summary>
    /// アプリケーションおよびシステムログのアーカイブ保存処理
    /// </summary>
    Task<LogExportResult> ExportLogsAsync();

    /// <summary>
    /// 最新のログ情報の取得処理
    /// </summary>
    Task<string> GetLatestLogAsync(int lineCount);

    /// <summary>
    /// 最新のLLM実行ログを取得する処理
    /// </summary>
    Task<string> GetLlmLogAsync(int lineCount);

    /// <summary>
    /// ログアーカイブの共有処理
    /// </summary>
    Task<bool> ShareLogsAsync();
}

/// <summary>
/// ログアーカイブの生成および保存の具体的な実装クラス
/// </summary>
public class LogExportService(
    IFileSaver fileSaver,
    IPlatformLogService platformLogService,
    IFileShareService fileShareService,
    ILlmLogDbService llmLogDbService,
    ILogger<LogExportService> logger
    ) : ILogExportService
{
    /// <summary>
    /// ファイル保存実行サービス
    /// </summary>
    private readonly IFileSaver _fileSaver = fileSaver;

    /// <summary>
    /// 診断ログ出力サービス
    /// </summary>
    private readonly ILogger<LogExportService> _logger = logger;

    /// <summary>
    /// プラットフォーム固有のログ取得サービス
    /// </summary>
    private readonly IPlatformLogService _platformLogService = platformLogService;

    /// <summary>
    /// ログファイルの格納ディレクトリパス
    /// </summary>
    private static string LogDirectory => LogSetup.GetLogDirectory();

    /// <summary>
    /// 構成ログの集約およびZIPアーカイブとしての保存実行処理
    /// </summary>
    public async Task<LogExportResult> ExportLogsAsync()
    {
        var tempZipPath = await CreateLogZipArchiveAsync();
        if (tempZipPath is null)
        {
            return new LogExportResult.NotFound();
        }

        try
        {
            using var zipStream = File.OpenRead(tempZipPath);
            var zipFileName = Path.GetFileName(tempZipPath);
            var result = await _fileSaver.SaveToDownloadsAsync(zipFileName, zipStream);

            if (result.IsSuccessful)
            {
                _logger.LogDebug("ログをZIPファイルとして保存しました: {ZipPath}", result.FilePath);
                return new LogExportResult.Success(result.FilePath);
            }

            return new LogExportResult.Cancelled();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ログのZIPエクスポート中にエラーが発生しました。");
            return new LogExportResult.Failure(ex);
        }
        finally
        {
            FileHelper.DeleteFileSafe(tempZipPath);
        }
    }

    /// <summary>
    /// ログアーカイブの共有処理
    /// </summary>
    public async Task<bool> ShareLogsAsync()
    {
        var tempZipPath = await CreateLogZipArchiveAsync();
        if (tempZipPath is null)
        {
            return false;
        }

        return await fileShareService.ShareFileAsync(tempZipPath, "ログの共有", "application/zip");
    }

    /// <summary>
    /// アプリケーションログとシステムログをまとめてZIPアーカイブとして作成する共通処理
    /// </summary>
    private async Task<string?> CreateLogZipArchiveAsync()
    {
        var directoryInfo = new DirectoryInfo(LogDirectory);
        if (!directoryInfo.Exists)
        {
            return null;
        }

        var appLogFiles = directoryInfo.GetFiles(LogConstants.LogFileSearchPattern);
        var osLog = await _platformLogService.GetDeviceSystemLogAsync(LogConstants.OsLogExportLineCount);
        var llmLogs = await llmLogDbService.GetLatestLogsAsync(LogConstants.LlmLogExportCount);

        if (appLogFiles.Length == 0 && string.IsNullOrEmpty(osLog) && llmLogs.Count == 0)
        {
            return null;
        }

        var timestamp = DateTime.Now.ToFileNameString();
        var tempZipPath = Path.Combine(FileSystem.CacheDirectory, $"AiTools_Logs_{timestamp}.zip");

        try
        {
            await using var fileStream = FileStreamFactory.CreateAsyncWriter(tempZipPath);
            await using var archive = await ZipArchiveFactory.CreateAsync(fileStream, ZipArchiveMode.Create);

            await AddFilesToArchiveAsync(archive, appLogFiles, "app_logs");

            if (!string.IsNullOrEmpty(osLog))
            {
                var osLogEntry = archive.CreateEntry($"os_logs/os_log_{timestamp}.txt", CompressionLevel.Optimal);
                await using var osLogEntryStream = osLogEntry.Open();
                await using var writer = new StreamWriter(osLogEntryStream, Encoding.UTF8);
                await writer.WriteAsync(osLog);
            }

            if (llmLogs.Count > 0)
            {
                var llmLogEntry = archive.CreateEntry($"llm_logs/llm_log_{timestamp}.json", CompressionLevel.Optimal);
                await using var llmLogEntryStream = llmLogEntry.Open();
                await JsonSerializer.SerializeAsync(llmLogEntryStream, llmLogs, AppJsonSerializerOptions.Pretty);
            }

            return tempZipPath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ログZIPアーカイブの作成に失敗しました。");
            FileHelper.DeleteFileSafe(tempZipPath);
            return null;
        }
    }

    /// <summary>
    /// 指定されたログファイルをZIPアーカイブに追加する共通処理
    /// </summary>
    private static async Task AddFilesToArchiveAsync(ZipArchive archive, FileInfo[] files, string entryPrefix)
    {
        foreach (var file in files)
        {
            var entry = archive.CreateEntry($"{entryPrefix}/{file.Name}", CompressionLevel.Optimal);
            using var entryStream = entry.Open();
            await using var fs = FileStreamFactory.CreateSharedAsyncReader(file.FullName);
            await fs.CopyToAsync(entryStream);
        }
    }

    /// <summary>
    /// 指定された検索パターンに一致する最新ファイルのパスを特定する共通処理
    /// </summary>
    private static string? GetLatestFilePath(string searchPattern)
    {
        var directoryInfo = new DirectoryInfo(LogDirectory);
        if (!directoryInfo.Exists)
        {
            return null;
        }

        return directoryInfo.GetFiles(searchPattern)
                            .OrderByDescending(f => f.LastWriteTimeUtc)
                            .FirstOrDefault()?.FullName;
    }

    private static string? GetLatestLogFilePath() => GetLatestFilePath(LogConstants.LogFileSearchPattern);

    /// <summary>
    /// 指定された行数の最新ログテキストの抽出処理
    /// </summary>
    public async Task<string> GetLatestLogAsync(int lineCount)
    {
        var sourceLogPath = GetLatestLogFilePath();
        if (string.IsNullOrEmpty(sourceLogPath))
        {
            return string.Empty;
        }

        return await Task.Run(async () =>
        {
            await using var fileStream = FileStreamFactory.CreateSharedAsyncReader(sourceLogPath);
            using var reader = new StreamReader(fileStream);

            var queue = new Queue<string>(lineCount);
            string? line;

            while ((line = await reader.ReadLineAsync()) is not null)
            {
                if (queue.Count >= lineCount)
                {
                    queue.Dequeue();
                }
                queue.Enqueue(line);
            }

            return string.Join(Environment.NewLine, queue);
        });
    }

    /// <summary>
    /// 最新のLLM実行ログを取得する処理
    /// </summary>
    public async Task<string> GetLlmLogAsync(int lineCount)
    {
        var logs = await llmLogDbService.GetLatestLogsAsync(lineCount);
        if (logs.Count == 0)
        {
            return string.Empty;
        }

        logs.Reverse();

        return JsonSerializer.Serialize(logs, AppJsonSerializerOptions.Pretty);
    }
}

/// <summary>
/// ログエクスポートの結果
/// </summary>
public closed record LogExportResult
{
    public sealed record Success(string ZipPath) : LogExportResult;
    public sealed record Cancelled : LogExportResult;
    public sealed record NotFound : LogExportResult;
    public sealed record Failure(Exception? Exception) : LogExportResult;
}