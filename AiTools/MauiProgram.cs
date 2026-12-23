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
                o => o.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery));
        });
        builder.Services.AddDbContextFactory<AppDbContext>(dbConfig);

        // 基盤となる永続化および設定管理サービスの登録
        builder.Services.AddSingleton<IStorageService, FileStorageService>();
        builder.Services.AddSingleton<IStorageUsageService, StorageUsageService>();
        builder.Services.AddSingleton<ISettingsService, SettingsService>();
        builder.Services.AddSingleton<IRetrySettingsProvider>(sp => sp.GetRequiredService<ISettingsService>());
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
        builder.Services.AddSingleton<IPlaybackCleanupService, PlaybackCleanupService>();
        builder.Services.AddSingleton<IDatabaseLockService, DatabaseLockService>();
        builder.Services.AddSingleton<IFabManagerService, FabManagerService>();
        builder.Services.AddScoped<IAppNavigationService, AppNavigationService>();

        // OS標準機能へのアクセスサービスの登録
        builder.Services.AddSingleton(FileSaver.Default);
        builder.Services.AddSingleton(Browser.Default);
        builder.Services.AddSingleton(Launcher.Default);
        builder.Services.AddSingleton(Clipboard.Default);
        builder.Services.AddSingleton(Connectivity.Current);
        builder.Services.AddSingleton(SecureStorage.Default);
        builder.Services.AddSingleton(FilePicker.Default);
        builder.Services.AddSingleton(Preferences.Default);
        builder.Services.AddSingleton(Microsoft.Maui.ApplicationModel.DataTransfer.Share.Default);

        // 業務ロジック共有サービスの登録
        builder.Services.AddSingleton<IAppDataFileSaver, AppDataFileSaver>();
        builder.Services.AddSingleton<IActiveAudioTracker, ActiveAudioTracker>();
        builder.Services.AddSingleton<IWavTempManager, WavTempManager>();
        builder.Services.AddSingleton<IAudioFileManager, AudioFileManager>();
        builder.Services.AddSingleton<IAudioCacheService, AudioCacheService>();
        builder.Services.AddSingleton<IWorkflowManagerService, WorkflowManagerService>();
        builder.Services.AddSingleton<IWorkflowFactory, WorkflowFactory>();
        builder.Services.AddSingleton<IStartWorkflowService, StartWorkflowService>();
        builder.Services.AddSingleton<IWorkflowNotifier, WorkflowNotifier>();
        builder.Services.AddSingleton<IWorkflowStateService, WorkflowStateService>();
        builder.Services.AddSingleton<IStateFactory, StateFactory>();
        builder.Services.AddSingleton<IRetryPolicyFactory, RetryPolicyFactory>();
        builder.Services.AddScoped<IDeepLinkHandler, DeepLinkHandler>();

        // 共通依存関係を保持するコンテナクラスの登録
        builder.Services.AddSingleton<DbServiceDependencies>();
        builder.Services.AddTransient<SharedComponentLogicDependencies>();
        builder.Services.AddSingleton<AppInitializationDependencies>();
        builder.Services.AddSingleton<AudioPlaybackDependencies>();

        // Lazy<T> の自動解決ルールを登録
        builder.Services.AddTransient(typeof(Lazy<>), typeof(Lazier<>));

        // 特定機能に特化した履歴および管理サービスの登録
        builder.Services.AddSingleton<IHistoryService, HistoryService>();
        builder.Services.AddSingleton<IHistoryManager, HistoryManager>();
        builder.Services.AddSingleton<IHistoryTransferService, HistoryTransferService>();
        builder.Services.AddSingleton<IAudioReferenceService, AudioReferenceService>();
        builder.Services.AddSingleton<ILlmLogDbService, LlmLogDbService>();
        builder.Services.AddSingleton<IAudioPlaybackDbService, AudioPlaybackDbService>();
        builder.Services.AddSingleton<IYouTubeAppService, YouTubeAppService>();
        builder.Services.AddTransient<IYahooNewsService, YahooNewsService>();

        // 各AIプロバイダーおよび生成処理サービスの登録
        builder.Services.AddSingleton<IAiProviderFactory, AiProviderFactory>();
        builder.Services.AddSingleton<IPromptBuilderService, PromptBuilderService>();
        builder.Services.AddSingleton<ITtsGenerationService, TtsGenerationService>();
        builder.Services.AddSingleton<ITextGenerationService, TextGenerationService>();
        builder.Services.AddTransient<ISttGenerationService, SttGenerationService>();
        builder.Services.AddTransient<ISttEngine, GeminiSttEngine>();
        builder.Services.AddSingleton<IGoogleCloudTtsVoiceService, GoogleCloudTtsVoiceService>();
        builder.Services.AddTransient<IGeminiService, GeminiService>();
        builder.Services.AddSingleton<ILlmLoggingService, LlmLoggingService>();

        // 各種AIモデルエンジンの構成
        // --- Gemini ---
        builder.Services.AddSingleton<Func<IGeminiApiClient>>(sp => sp.GetRequiredService<IGeminiApiClient>);
        builder.Services.AddSingleton<IGeminiModelService, GeminiModelService>();
        builder.Services.AddKeyedSingleton<IAiModelService>(AiProviderType.Gemini, (sp, key) => sp.GetRequiredService<IGeminiModelService>());
        // --- OpenRouter ---
        builder.Services.AddSingleton<Func<IOpenRouterService>>(sp => sp.GetRequiredService<IOpenRouterService>);
        builder.Services.AddSingleton<IOpenRouterModelService, OpenRouterModelService>();
        builder.Services.AddKeyedSingleton<IAiModelService>(AiProviderType.OpenRouter, (sp, key) => sp.GetRequiredService<IOpenRouterModelService>());

        // 生成サービスのプロバイダー登録
        builder.Services.AddKeyedTransient<IAiProvider>(AiProviderType.Gemini, (sp, key) => sp.GetRequiredService<IGeminiService>());
        builder.Services.AddKeyedTransient<IAiProvider>(AiProviderType.OpenRouter, (sp, key) => sp.GetRequiredService<IOpenRouterService>());

        // 音声合成再生エンジンの登録
        builder.Services.AddKeyedTransient<ITtsEngine, GeminiTtsEngine>(TtsProviderType.Gemini);
        builder.Services.AddKeyedTransient<ITtsEngine, GoogleCloudTtsEngine>(TtsProviderType.GoogleCloud);
        builder.Services.AddSingleton<ITtsEngineFactory, TtsEngineFactory>();

        // OS固有機能の実装サービスの登録
        builder.Services.AddSingleton<ILocalNotificationService, LocalNotificationService>();
        builder.Services.AddSingleton<INetworkConditionService, NetworkConditionService>();
        builder.Services.AddSingleton<IPlatformLogService, PlatformLogService>();
        builder.Services.AddSingleton<IAudioPlaybackService, AudioPlaybackService>();
        builder.ConfigurePlatformServices();

        // 通信インターセプタおよびハンドラの登録
        builder.Services.AddTransient<LoggingHandler>();
        builder.Services.AddTransient<ConnectivityHandler>();

        // 各種外部APIクライアントの登録
        builder.Services.AddSingleton<IYouTubeApiClient, YouTubeApiClient>();
        builder.Services.AddSingleton<IGoogleCloudTtsApiClient, GoogleCloudTtsApiClient>();

        // ニュース収集用クライアントの構成
        builder.Services.AddHttpClient<IYahooNewsScraper, YahooNewsScraper>(client =>
        {
            client.DefaultRequestHeaders.Add("Referer", "https://news.yahoo.co.jp/");

        }).ConfigureCommonHttpClientSettings<YahooNewsScraper>();

        // AI生成用APIクライアントの構成
        builder.Services.AddHttpClient<IGeminiApiClient, GeminiApiClient>(client =>
        {
            client.BaseAddress = new Uri("https://generativelanguage.googleapis.com");
        }).ConfigureCommonHttpClientSettings<GeminiApiClient>();

        // ファイル管理用APIクライアントの構成
        builder.Services.AddHttpClient<IGoogleFileService, GoogleFileService>(client =>
        {
            client.BaseAddress = new Uri("https://generativelanguage.googleapis.com");
        }).ConfigureCommonHttpClientSettings<GoogleFileService>();

        // 動画プラットフォーム連携クライアントの構成
        builder.Services.AddHttpClient<IYouTubeExplodeService, YouTubeExplodeService>()
            .ConfigureCommonHttpClientSettings<YouTubeExplodeService>();

        // 外部プロバイダー連携クライアントの構成
        builder.Services.AddHttpClient<IOpenRouterService, OpenRouterService>(client =>
        {
            client.BaseAddress = new Uri("https://openrouter.ai/api/v1/");
        }).ConfigureCommonHttpClientSettings<OpenRouterService>();

#if DEBUG
        // 開発者ツールの有効化
        builder.Services.AddBlazorWebViewDeveloperTools();
#endif
        // ログ出力基盤の構成
        builder.UseSerilog();

        // Core層のイベントディスパッチャへMAUIのMainThreadとSerilogを接続
        EventDispatcher.InvokeOnMainThreadAsync = MainThread.InvokeOnMainThreadAsync;
        EventDispatcher.OnHandlerException = ex => Log.Error(ex, "イベントハンドラの実行中にエラーが発生しました。");

        // アプリケーションインスタンスの生成とサービスヘルパーの初期化
        var app = builder.Build();
        ServiceHelper.Initialize(app.Services);

        // ドメイン全体における未処理例外の捕捉設定
        AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
        {
            GlobalCrashHandler.HandleException(e.ExceptionObject as Exception, "AppDomain");
        };

        // 非同期タスクにおける未処理例外の捕捉設定
        TaskScheduler.UnobservedTaskException += (sender, e) =>
        {
            GlobalCrashHandler.HandleException(e.Exception, "TaskScheduler");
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