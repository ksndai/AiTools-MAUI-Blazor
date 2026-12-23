namespace AiTools.Components.Layout;

/// <summary>
/// アプリケーションのメインレイアウト制御
/// </summary>
public partial class MainLayout
{
    /// <summary>
    /// 設定機能の情報
    /// </summary>
    private FeatureInfo? _settingInfo;

    /// <summary>
    /// 例外補足境界
    /// </summary>
    private ErrorBoundary? _errorBoundary;

    /// <summary>
    /// 画面サイズ監視の購読ID
    /// </summary>
    private readonly Guid _subscriptionId = Guid.NewGuid();

    /// <summary>
    /// コンテンツ下部の余白高取得
    /// </summary>
    private int BottomContentSpacerHeight => FabManagerService.BottomContentSpacerHeight;

    /// <summary>
    /// 内部プレイヤーの有効状態取得
    /// </summary>
    private bool IsInternalPlayer => SettingsService.IsInternalPlayer;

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
        FabManagerService.OnChange += OnFabManagerChanged;
        UiStateService.OnBackButtonPressed += HandleBackButtonPressed;

        // 起動時ルーティングの実行
        await DeepLinkHandler.HandleStartupNavigationAsync();
    }

    /// <summary>
    /// 初期レンダリング後の表示領域監視開始
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            try
            {
                await BreakpointService.SubscribeAsync(_subscriptionId, async (e) =>
                {
                    await UiStateService.UpdateBreakpoint(e.Breakpoint);
                }, fireImmediately: true);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "画面サイズ監視の開始に失敗しました。");
            }
        }

        await base.OnAfterRenderAsync(firstRender);
    }

    /// <summary>
    /// インスタンス破棄時のイベント購読解除
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        // イベントハンドラの登録解除
        AppInitializationService.OnStateChanged -= HandleInitStateChanged;
        SettingsService.OnSettingsChanged -= OnSettingsChanged;
        FabManagerService.OnChange -= OnFabManagerChanged;
        UiStateService.OnBackButtonPressed -= HandleBackButtonPressed;

        try
        {
            await BreakpointService.UnsubscribeAsync(_subscriptionId);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "画面サイズ監視の解除に失敗しました。");
        }

        await base.DisposeAsync();

        // ファイナライザの呼び出し抑制
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// 設定変更に伴うUI更新
    /// </summary>
    private async Task OnSettingsChanged()
    {
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// ボタン管理状態変更に伴うUI更新
    /// </summary>
    private async Task OnFabManagerChanged()
    {
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// 初期化ステータス変更に伴う再描画と画面遷移
    /// </summary>
    private async Task HandleInitStateChanged()
    {
        try
        {
            // 最新状態の反映
            await InvokeAsync(StateHasChanged);

            // 遷移要求の再評価
            await DeepLinkHandler.HandleStartupNavigationAsync();
        }
        catch (Exception ex)
        {
            // 状態変更失敗時のログ記録
            Logger.LogError(ex, "初期化状態変更の処理中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// システム戻る操作の制御
    /// </summary>
    private async Task HandleBackButtonPressed()
    {
        // 履歴の遡及実行
        await AppNavigationService.GoBackAsync();
    }

    /// <summary>
    /// 主要画面への遷移
    /// </summary>
    private void GoBackToHome()
    {
        Logic.NavigateTo(AppPage.Main);
    }

    /// <summary>
    /// 設定画面への遷移
    /// </summary>
    private void GoBackToSettings()
    {
        Logic.NavigateTo(AppPage.Settings);
    }

    /// <summary>
    /// 設定ページ滞在状況の確認
    /// </summary>
    private bool IsOnSettingsPage()
    {
        return AppNavigationService.IsOnPage(AppPage.Settings);
    }
}