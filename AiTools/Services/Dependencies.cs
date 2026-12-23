namespace AiTools.Services;

/// <summary>
/// 共通コンポーネントの依存関係を保持するコンテナクラス
/// </summary>
public class SharedComponentLogicDependencies(
    IAppNavigationService navigationService,
    IDialogService dialogService,
    ISnackbar snackbar,
    ILoggerFactory loggerFactory,
    IBrowser browser,
    ILauncher launcher,
    IJSRuntime jsRuntime,
    IClipboard clipboard,
    IWorkflowStateService workflowStateService,
    IUiStateService uiState,
    IFeatureService featureService,
    IFabManagerService fabManager,
    ISettingsService settingsService,
    IAudioFileManager audioFileManager,
    IWorkflowManagerService workflowManagerService,
    IStartWorkflowService startWorkflowService,
    IHistoryService historyService,
    IHistoryManager historyManager,
    IStateFactory stateFactory)
{
    public IAppNavigationService NavigationService { get; } = navigationService;
    public IDialogService DialogService { get; } = dialogService;
    public ISnackbar Snackbar { get; } = snackbar;
    public ILoggerFactory LoggerFactory { get; } = loggerFactory;
    public IBrowser Browser { get; } = browser;
    public ILauncher Launcher { get; } = launcher;
    public IJSRuntime JSRuntime { get; } = jsRuntime;
    public IClipboard Clipboard { get; } = clipboard;
    public IWorkflowStateService WorkflowStateService { get; } = workflowStateService;
    public IUiStateService UiState { get; } = uiState;
    public IFeatureService FeatureService { get; } = featureService;
    public IFabManagerService FabManager { get; } = fabManager;
    public ISettingsService SettingsService { get; } = settingsService;
    public IAudioFileManager AudioFileManager { get; } = audioFileManager;
    public IWorkflowManagerService WorkflowManagerService { get; } = workflowManagerService;
    public IStartWorkflowService StartWorkflowService { get; } = startWorkflowService;
    public IHistoryService HistoryService { get; } = historyService;
    public IHistoryManager HistoryManager { get; } = historyManager;
    public IStateFactory StateFactory { get; } = stateFactory;
}

/// <summary>
/// アプリケーション初期化サービスに必要な依存関係を保持するコンテナクラス
/// </summary>
public class AppInitializationDependencies(
    ISettingsService settingsService,
    IDbContextFactory<AppDbContext> dbFactory,
    IDatabaseLockService databaseLockService,
    IAudioPlaybackService audioPlaybackService,
    IAudioFileManager audioFileManager,
    ILogger<AppInitializationService> logger,
    Lazy<IGeminiModelService> geminiModelService,
    Lazy<IOpenRouterModelService> openRouterModelService,
    Lazy<IGoogleCloudTtsVoiceService> googleCloudTtsVoiceService,
    Lazy<IHistoryManager> historyManager)
{
    public ISettingsService SettingsService { get; } = settingsService;
    public IDbContextFactory<AppDbContext> DbFactory { get; } = dbFactory;
    public IDatabaseLockService DatabaseLockService { get; } = databaseLockService;
    public IAudioPlaybackService AudioPlaybackService { get; } = audioPlaybackService;
    public IAudioFileManager AudioFileManager { get; } = audioFileManager;
    public ILogger<AppInitializationService> Logger { get; } = logger;
    public Lazy<IGeminiModelService> GeminiModelService { get; } = geminiModelService;
    public Lazy<IOpenRouterModelService> OpenRouterModelService { get; } = openRouterModelService;
    public Lazy<IGoogleCloudTtsVoiceService> GoogleCloudTtsVoiceService { get; } = googleCloudTtsVoiceService;
    public Lazy<IHistoryManager> HistoryManager { get; } = historyManager;
}

/// <summary>
/// 音声再生サービスで必要となる依存関係を保持するコンテナクラス
/// </summary>
public class AudioPlaybackDependencies(
    ILoggerFactory loggerFactory,
    ISettingsService settingsService,
    IWavTempManager wavTempManager,
    IActiveAudioTracker activeAudioTracker,
    IAudioPlaybackDbService audioPlaybackDbService)
{
    public ILoggerFactory LoggerFactory { get; } = loggerFactory;
    public ISettingsService SettingsService { get; } = settingsService;
    public IWavTempManager WavTempManager { get; } = wavTempManager;
    public IActiveAudioTracker ActiveAudioTracker { get; } = activeAudioTracker;
    public IAudioPlaybackDbService AudioPlaybackDbService { get; } = audioPlaybackDbService;
}