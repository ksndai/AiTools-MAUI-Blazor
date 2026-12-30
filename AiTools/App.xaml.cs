namespace AiTools;

/// <summary>
/// アプリケーション全体のライフサイクル管理およびウィンドウ制御を行うメインクラス
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// アプリケーション初期化サービス
    /// </summary>
    private readonly IAppInitializationService _initService;

    /// <summary>
    /// UIの状態管理サービス
    /// </summary>
    private readonly IUiStateService _uiState;

    /// <summary>
    /// ローカル通知制御サービス
    /// </summary>
    private readonly ILocalNotificationService _notificationService;

    /// <summary>
    /// アプリケーション終了処理サービス
    /// </summary>
    private readonly IAppShutdownService _shutdownService;

    /// <summary>
    /// 依存サービスの注入とコンポーネントの初期化
    /// </summary>
    public App(
        IAppInitializationService initService,
        IUiStateService uiState,
        ILocalNotificationService notificationService,
        IAppShutdownService shutdownService)
    {
        InitializeComponent();
        _initService = initService;
        _uiState = uiState;
        _notificationService = notificationService;
        _shutdownService = shutdownService;
    }

    /// <summary>
    /// メインウィンドウの作成とライフサイクルイベントの構成
    /// </summary>
    protected override Window CreateWindow(IActivationState? activationState)
    {
        // ウィンドウの生成とメインページの指定
        var window = new Window(new MainPage())
        {
            Title = "AiTools"
        };

        // メインスレッドでの非同期初期化処理の実行
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await _initService.InitializeAsync();
        });

        // ウィンドウの状態変化に応じたイベントハンドラの登録
        window.Activated += OnWindowActivated;
        window.Deactivated += OnWindowDeactivated;

        // ウィンドウ破棄時のクリーンアップ処理の登録
        window.Destroying += (s, e) =>
        {
            _shutdownService.Shutdown();
        };

        return window;
    }

    /// <summary>
    /// ウィンドウがフォアグラウンドに遷移した際の制御
    /// </summary>
    private async void OnWindowActivated(object? sender, EventArgs e)
    {
        try
        {
            // アプリケーション状態の更新
            await _uiState.SetInBackground(false);

            // 蓄積された通知の消去
            await _notificationService.ClearAllAsync();
        }
        catch (Exception ex)
        {
            // 活性化処理中の例外記録
            AppLog.Error(ex, "ウィンドウのアクティベーション処理中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// ウィンドウがバックグラウンドに遷移した際の制御
    /// </summary>
    private async void OnWindowDeactivated(object? sender, EventArgs e)
    {
        try
        {
            // アプリケーション状態の更新
            await _uiState.SetInBackground(true);
        }
        catch (Exception ex)
        {
            // 非活性化処理中の例外記録
            AppLog.Error(ex, "ウィンドウの非アクティベーション処理中にエラーが発生しました。");
        }
    }
}