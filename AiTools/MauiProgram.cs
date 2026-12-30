namespace AiTools;

/// <summary>
/// アプリケーションの構成およびサービス登録を行うエントリポイント
/// </summary>
public static class MauiProgram
{
    /// <summary>
    /// 依存関係の解決およびアプリケーション構成の構築
    /// </summary>
    public static MauiApp CreateMauiApp()
    {
        // アプリケーションビルダーの初期化
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit();

        // UIフレームワークおよび表示コンポーネントの構成
        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddMudMarkdownServices();
        builder.Services.AddMudServices(config =>
        {
            config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.TopLeft;
            config.SnackbarConfiguration.PreventDuplicates = false;
            config.SnackbarConfiguration.NewestOnTop = true;
            config.SnackbarConfiguration.ShowCloseIcon = true;
            config.SnackbarConfiguration.RequireInteraction = false;
            config.SnackbarConfiguration.VisibleStateDuration = 3000;
            config.SnackbarConfiguration.HideTransitionDuration = 100;
            config.SnackbarConfiguration.ShowTransitionDuration = 100;
            config.SnackbarConfiguration.SnackbarVariant = Variant.Filled;
            config.SnackbarConfiguration.MaxDisplayedSnackbars = 10;
            config.SnackbarConfiguration.ClearAfterNavigation = false;
        });

        // データベース接続およびコンテキストの構成
        string dbPath = Path.Combine(FileSystem.AppDataDirectory, DatabaseConstants.FileName);
        var dbConfig = new Action<DbContextOptionsBuilder>(options =>
        {
            options.UseSqlite($"Filename={dbPath}",
                o => o.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
                .AddInterceptors(SqlitePragmaConnectionInterceptor.Instance);
        });
        builder.Services.AddDbContextFactory<AppDbContext>(dbConfig);

        // 基盤となる永続化および設定管理サービスの登録
        builder.Services.AddSingleton<IStorageService, FileStorageService>();
        builder.Services.AddSingleton<ISettingsService, SettingsService>();
        builder.Services.AddSingleton<IAppSettingsProvider>(sp => sp.GetRequiredService<ISettingsService>());
        builder.Services.AddSingleton<ISettingsIntegrityService, SettingsIntegrityService>();
        builder.Services.AddSingleton<ISettingsTransferService, SettingsTransferService>();
        builder.Services.AddSingleton<IFileShareService, FileShareService>();
        builder.Services.AddSingleton<IAppInitializationService, AppInitializationService>();
        builder.Services.AddSingleton<IAppShutdownService, AppShutdownService>();
        builder.Services.AddSingleton<IDeepLinkStateService, DeepLinkStateService>();
        builder.Services.AddSingleton<IUiStateService, UiStateService>();
        builder.Services.AddSingleton<IFeatureService, FeatureService>();
        builder.Services.AddSingleton<IPermissionService, PermissionService>();
        builder.Services.AddSingleton<ILogExportService, LogExportService>();
        builder.Services.AddSingleton<IDatabaseLockService, DatabaseLockService>();
        builder.Services.AddScoped<IAppNavigationService, AppNavigationService>();

        // OS標準機能へのアクセスサービスの登録
        builder.Services.AddSingleton(FileSaver.Default);
        builder.Services.AddSingleton(Browser.Default);
        builder.Services.AddSingleton(Clipboard.Default);
        builder.Services.AddSingleton(Connectivity.Current);
        builder.Services.AddSingleton(SecureStorage.Default);
        builder.Services.AddSingleton(FilePicker.Default);
        builder.Services.AddSingleton(Microsoft.Maui.ApplicationModel.DataTransfer.Share.Default);

        // 業務ロジック共有サービスの登録
        builder.Services.AddSingleton<IAudioFileManager, AudioFileManager>();
        builder.Services.AddSingleton<IAudioCacheService, AudioCacheService>();
        builder.Services.AddSingleton<IWorkflowManagerService, WorkflowManagerService>();
        builder.Services.AddSingleton<IWorkflowNotifier, WorkflowNotifier>();
        builder.Services.AddSingleton<ContentFetchService>();
        builder.Services.AddSingleton<IStartWorkflowService, StartWorkflowService>();
        builder.Services.AddSingleton<IStateFactory, StateFactory>();
        builder.Services.AddSingleton<IRetryService, RetryService>();
        builder.Services.AddScoped<IDeepLinkHandler, DeepLinkHandler>();
        builder.Services.AddScoped<SharedComponentLogic>();

        // 共通依存関係を保持するコンテナクラスの登録
        builder.Services.AddSingleton<DbServiceDependencies>();
        builder.Services.AddSingleton<AudioPlaybackDependencies>();

        // 特定機能に特化した履歴および管理サービスの登録
        builder.Services.AddSingleton<IHistoryService, HistoryService>();
        builder.Services.AddSingleton<IHistoryManager, HistoryManager>();
        builder.Services.AddSingleton<IHistoryTransferService, HistoryTransferService>();
        builder.Services.AddSingleton<ILlmLogService, LlmLogService>();
        builder.Services.AddSingleton<IYahooNewsService, YahooNewsService>();

        // 各AIプロバイダーおよび生成処理サービスの登録
        builder.Services.AddSingleton<IAiProviderFactory, AiProviderFactory>();
        builder.Services.AddSingleton<IPromptBuilderService, PromptBuilderService>();
        builder.Services.AddSingleton<ITtsGenerationService, TtsGenerationService>();
        builder.Services.AddSingleton<ITextGenerationService, TextGenerationService>();
        builder.Services.AddSingleton<ISttGenerationService, SttGenerationService>();
        builder.Services.AddSingleton<IGoogleCloudTtsVoiceService, GoogleCloudTtsVoiceService>();
        builder.Services.AddSingleton<IGeminiService, GeminiService>();
        builder.Services.AddSingleton<IOpenRouterService, OpenRouterService>();

        // 各種AIモデル管理サービスの構成
        builder.Services.AddSingleton<IGeminiModelService, GeminiModelService>();
        builder.Services.AddSingleton<IOpenRouterModelService, OpenRouterModelService>();

        // 生成サービスのプロバイダー登録
        builder.Services.AddKeyedSingleton<IAiProvider, GeminiService>(AiProviderType.Gemini);
        builder.Services.AddKeyedSingleton<IAiProvider, OpenRouterService>(AiProviderType.OpenRouter);

        // 音声合成再生エンジンの登録
        builder.Services.AddKeyedTransient<ITtsEngine, GeminiTtsEngine>(TtsProviderType.Gemini);
        builder.Services.AddKeyedTransient<ITtsEngine, GoogleCloudTtsEngine>(TtsProviderType.GoogleCloud);
        builder.Services.AddSingleton<ITtsEngineFactory, TtsEngineFactory>();

        // OS固有機能の実装サービスの登録
        builder.Services.AddSingleton<ILocalNotificationService, LocalNotificationService>();
        builder.Services.AddSingleton<INetworkConditionService, NetworkConditionService>();
        builder.Services.AddSingleton<IPlatformLogService, PlatformLogService>();
        builder.Services.AddSingleton<IAudioPlaybackService, AudioPlaybackService>();
        builder.Services.AddSingleton<IAudioEncoderService, AudioEncoderService>();

        // 通信インターセプタおよびハンドラの登録
        builder.Services.AddTransient<ConnectivityHandler>();

        // YouTube Data APIクライアントの構成（Named Client + Singleton）
        builder.Services.AddHttpClient(YouTubeApiClient.HttpClientName, client =>
        {
            client.BaseAddress = new Uri("https://www.googleapis.com/youtube/v3/");
        }).ConfigureCommonHttpClientSettings();
        builder.Services.AddSingleton<IYouTubeApiClient, YouTubeApiClient>();

        // Google Cloud TTSクライアントの構成（Named Client + Singleton）
        builder.Services.AddHttpClient(GoogleCloudTtsApiClient.HttpClientName, client =>
        {
            client.BaseAddress = new Uri("https://texttospeech.googleapis.com");
        }).ConfigureCommonHttpClientSettings();
        builder.Services.AddSingleton<IGoogleCloudTtsApiClient, GoogleCloudTtsApiClient>();

        // ニュース収集用クライアントの構成（Named Client + Singleton）
        builder.Services.AddHttpClient(YahooNewsScraper.HttpClientName, client =>
        {
            client.DefaultRequestHeaders.Add("Referer", "https://news.yahoo.co.jp/");
        }).ConfigureScraperHeaders()
          .ConfigureCommonHttpClientSettings();
        builder.Services.AddSingleton<IYahooNewsScraper, YahooNewsScraper>();

        // AI生成用APIクライアントの構成（Named Client + Singleton）
        builder.Services.AddHttpClient(GeminiApiClient.HttpClientName, client =>
        {
            client.BaseAddress = new Uri("https://generativelanguage.googleapis.com");
        }).ConfigureCommonHttpClientSettings();
        builder.Services.AddSingleton<IGeminiApiClient, GeminiApiClient>();

        // ファイル管理用APIクライアントの構成（Named Client + Singleton）
        builder.Services.AddHttpClient(GoogleFileService.HttpClientName, client =>
        {
            client.BaseAddress = new Uri("https://generativelanguage.googleapis.com");
        }).ConfigureCommonHttpClientSettings();
        builder.Services.AddSingleton<IGoogleFileService, GoogleFileService>();

        // 動画プラットフォーム連携クライアントの構成（Named Client + Singleton）
        builder.Services.AddHttpClient(YouTubeExplodeService.HttpClientName)
            .ConfigureCommonHttpClientSettings();
        builder.Services.AddSingleton<IYouTubeExplodeService, YouTubeExplodeService>();

        // 外部プロバイダー連携クライアントの構成（Named Client + Singleton）
        builder.Services.AddHttpClient(OpenRouterApiClient.HttpClientName, client =>
        {
            client.BaseAddress = new Uri("https://openrouter.ai/api/v1/");
        }).ConfigureCommonHttpClientSettings();
        builder.Services.AddSingleton<IOpenRouterApiClient, OpenRouterApiClient>();

#if DEBUG
        // 開発者ツールの有効化
        builder.Services.AddBlazorWebViewDeveloperTools();
#endif
        // ログ出力基盤の構成
        builder.UseSerilog();

        // Core層のイベントディスパッチャへMAUIのMainThreadを接続
        EventDispatcher.InvokeOnMainThreadAsync = MainThread.InvokeOnMainThreadAsync;

        // アプリケーションインスタンスの生成とサービスヘルパーの初期化
        var app = builder.Build();
        ServiceHelper.Initialize(app.Services);

        AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
        {
            GlobalCrashHandler.HandleException(e.ExceptionObject as Exception, "AppDomain");
        };

        // プロセスは継続するためロガーを閉じずエラー記録のみ行う
        TaskScheduler.UnobservedTaskException += (sender, e) =>
        {
            AppLog.Error(e.Exception, "[TaskScheduler] 未観測のタスク例外が発生しました。");
            e.SetObserved();
        };

        return app;
    }
}

/// <summary>
/// アプリケーションビルダーに対するロギング機能の拡張
/// </summary>
public static class MauiAppBuilderExtensions
{
    /// <summary>
    /// Serilogによるログ出力構成の適用
    /// </summary>
    public static MauiAppBuilder UseSerilog(this MauiAppBuilder builder)
    {
        // ログ構成の初期化とプロバイダーの入れ替え
        LogSetup.Initialize();
        builder.Logging.ClearProviders();
        builder.Logging.AddSerilog(dispose: true);
        return builder;
    }
}