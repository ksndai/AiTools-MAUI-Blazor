namespace AiTools.Components.Layout;

/// <summary>
/// アプリケーションのメインレイアウト制御
/// </summary>
public partial class MainLayout : IDisposable
{
    /// <summary>
    /// 設定機能の情報
    /// </summary>
    private FeatureInfo? _settingInfo;

    /// <summary>
    /// 例外補足境界
    /// </summary>
    private ErrorBoundary? _errorBoundary;

    private bool _isPlayerVisible;
    private bool? _isWorkflowMessageMinimized;

    // 未操作時は設定値を初期値として参照（起動時の設定読み込み完了後に正しく反映させるため遅延評価）
    private bool IsWorkflowMessageMinimized =>
        _isWorkflowMessageMinimized ?? SettingsService.GetCurrentSettings().Ui.IsWorkflowMessageMinimized;

    private int PlayerHeight => _isPlayerVisible ? LayoutConstants.FloatingAudioPlayerHeight : 0;

    /// <summary>
    /// 視覚テーマの定義
    /// </summary>
    private readonly MudTheme _currentTheme = new()
    {
        Typography = new Typography
        {
            Default = new DefaultTypography
            {
                FontFamily = ["sans-serif"]
            }
        },
        ZIndex = new ZIndex
        {
            Drawer = LayoutConstants.DrawerZIndex,
            Popover = LayoutConstants.PopoverZIndex,
            AppBar = LayoutConstants.AppBarZIndex,
            Dialog = LayoutConstants.DialogZIndex,
            Snackbar = LayoutConstants.SnackbarZIndex,
            Tooltip = LayoutConstants.TooltipZIndex,
        }
    };

    /// <summary>
    /// コンポーネントの初期化と外部イベントの登録
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        // 静的情報の参照取得
        _settingInfo = FeatureService.GetFeatureInfo(AppPage.Settings);

        // サービス層のイベントハンドラ登録
        AppInitializationService.OnStateChanged += HandleInitStateChanged;
        SettingsService.OnSettingsChanged += OnSettingsChanged;
        UiStateService.OnBackButtonPressed += HandleBackButtonPressed;

        // 起動時ルーティングの実行
        DeepLinkHandler.HandleStartupNavigation();
    }

    /// <summary>
    /// インスタンス破棄時のイベント購読解除
    /// </summary>
    public void Dispose()
    {
        AppInitializationService.OnStateChanged -= HandleInitStateChanged;
        SettingsService.OnSettingsChanged -= OnSettingsChanged;
        UiStateService.OnBackButtonPressed -= HandleBackButtonPressed;
        GC.SuppressFinalize(this);
    }

    private Task OnSettingsChanged() => InvokeAsync(() =>
    {
        StateHasChanged();
        DeepLinkHandler.HandleStartupNavigation();
    });

    private void TogglePlayerVisible() => _isPlayerVisible = !_isPlayerVisible;

    private void ToggleWorkflowMessageMinimized() => _isWorkflowMessageMinimized = !IsWorkflowMessageMinimized;

    private async Task HandleInitStateChanged()
    {
        try
        {
            await InvokeAsync(() =>
            {
                StateHasChanged();
                DeepLinkHandler.HandleStartupNavigation();
            });
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "初期化状態変更の処理中にエラーが発生しました。");
        }
    }

    private Task HandleBackButtonPressed() => InvokeAsync(AppNavigationService.GoBackAsync);

    /// <summary>
    /// ログ表示ダイアログの表示
    /// </summary>
    private Task OpenLogDialogAsync() => Logic.OpenLogDialogAsync();

    /// <summary>
    /// 主要画面への遷移
    /// </summary>
    private void GoBackToHome()
    {
        AppNavigationService.NavigateTo(AppPage.Main);
    }

    /// <summary>
    /// 設定画面への遷移
    /// </summary>
    private void GoBackToSettings()
    {
        AppNavigationService.NavigateTo(AppPage.Settings);
    }

    /// <summary>
    /// 設定ページ滞在状況の確認
    /// </summary>
    private bool IsOnSettingsPage()
    {
        return AppNavigationService.IsOnPage(AppPage.Settings);
    }
}