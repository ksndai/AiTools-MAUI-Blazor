namespace AiTools.Services;

/// <summary>
/// ログ出力環境の初期化および設定を管理する静的クラス
/// </summary>
public static class LogSetup
{
    private const string ShortSourcePropertyName = "ShortSource";

    /// <summary>
    /// ログレベル動的切り替え用スイッチ
    /// </summary>
    public static readonly LoggingLevelSwitch LevelSwitch = new();

    /// <summary>
    /// ログレベルの動的変更処理
    /// </summary>
    public static void SetLogLevel(LogEventLevel level)
    {
        LevelSwitch.MinimumLevel = level;
    }

    /// <summary>
    /// ロガーの初期化および出力設定の構築処理
    /// </summary>
    public static void Initialize()
    {
        // ログ格納ディレクトリの生成
        var logDirectory = GetLogDirectory();
        if (!Directory.Exists(logDirectory))
        {
            Directory.CreateDirectory(logDirectory);
        }
        var logFilePath = GetLogFilePath();

        // 既存ロガーの破棄処理
        Log.CloseAndFlush();

        string outputTemplate = "{Timestamp:" + LogConstants.LogDateTimeFormat + "} [{Level:u3}] {Message:lj}{" + ShortSourcePropertyName + "}{NewLine}{Exception}";

        // ロガー構造の構築
        var loggerConfig = new LoggerConfiguration()
            .MinimumLevel.ControlledBy(LevelSwitch)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("System.Net.Http", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.With<ShortSourceContextEnricher>()
            .WriteTo.File(logFilePath,
                rollingInterval: RollingInterval.Day,
                shared: true,
                outputTemplate: outputTemplate,
                fileSizeLimitBytes: 10 * 1024 * 1024,
                rollOnFileSizeLimit: true,
                retainedFileCountLimit: 7);

#if DEBUG
        loggerConfig = loggerConfig.WriteTo.Debug(outputTemplate: outputTemplate);
#endif

        Log.Logger = loggerConfig.CreateLogger();
    }

    /// <summary>
    /// ログファイルを格納するディレクトリパスの取得処理
    /// </summary>
    public static string GetLogDirectory() => Path.Combine(FileSystem.AppDataDirectory, LogConstants.LogFolderName);

    /// <summary>
    /// 標準アプリケーションログのファイルパスの取得処理
    /// </summary>
    public static string GetLogFilePath() => Path.Combine(GetLogDirectory(), LogConstants.LogFileName);

    /// <summary>
    /// ソース名称の省略
    /// </summary>
    private sealed class ShortSourceContextEnricher : ILogEventEnricher
    {
        public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
        {
            if (logEvent.Properties.TryGetValue(Constants.SourceContextPropertyName, out var value) &&
                value is ScalarValue { Value: string fullName })
            {
                var shortName = fullName[(fullName.LastIndexOf('.') + 1)..];
                if (!string.IsNullOrEmpty(shortName))
                {
                    logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(ShortSourcePropertyName, $" - [{shortName}]"));
                }
            }
        }
    }
}