namespace AiTools.Services;

/// <summary>
/// ディープリンクによるナビゲーション制御のインターフェース
/// </summary>
public interface IDeepLinkHandler : IDisposable
{
    /// <summary>
    /// 保留中のディープリンク（通知ペイロード・共有URL）に基づくナビゲーション処理の実行
    /// </summary>
    void HandleStartupNavigation();
}

/// <summary>
/// 共有URLや通知等の外部リクエストに基づく遷移制御の管理
/// </summary>
public partial class DeepLinkHandler : IDeepLinkHandler
{
    /// <summary>
    /// ディープリンク状態管理サービス
    /// </summary>
    private readonly IDeepLinkStateService _deepLinkState;

    /// <summary>
    /// アプリ初期化状態管理サービス
    /// </summary>
    private readonly IAppInitializationService _initService;

    /// <summary>
    /// 画面遷移管理サービス
    /// </summary>
    private readonly IAppNavigationService _navigationService;
    private readonly ISettingsService _settingsService;

    /// <summary>
    /// 依存サービスの注入およびイベント購読の開始
    /// </summary>
    public DeepLinkHandler(
        IDeepLinkStateService deepLinkState,
        IAppInitializationService initService,
        IAppNavigationService navigationService,
        ISettingsService settingsService)
    {
        _deepLinkState = deepLinkState;
        _initService = initService;
        _navigationService = navigationService;
        _settingsService = settingsService;

        // 受信イベントの登録
        _deepLinkState.OnDeepLinkReceivedAsync += OnDeepLinkReceivedAsync;
    }

    /// <summary>
    /// 保留中の遷移要求を確認し、初期化完了後であれば画面遷移を実行する
    /// </summary>
    public void HandleStartupNavigation()
    {
        // 未初期化または設定未完了の状態では消費せず保留したまま待機する
        if (!_initService.IsInitialized || _settingsService.ValidationError is not null)
        {
            return;
        }

        // 通知ペイロードからの遷移を優先して処理
        if (_deepLinkState.TryConsumeNavigationPayload(out var payload))
        {
            NavigateByPayload(payload);
            return;
        }

        // 共有URLからの遷移処理
        if (_deepLinkState.TryConsumeSharedUrl(out var url))
        {
            NavigateBySharedUrl(url);
        }
    }

    /// <summary>
    /// ディープリンク受信イベントのハンドリング
    /// </summary>
    private Task OnDeepLinkReceivedAsync()
    {
        HandleStartupNavigation();
        return Task.CompletedTask;
    }

    /// <summary>
    /// 共有URLの解析および適切なページへの遷移制御
    /// </summary>
    private void NavigateBySharedUrl(string url)
    {
        // YahooニュースURLの判定
        if (YahooNewsUrlValidator.GetValidUrl(url) is not null)
        {
            _navigationService.NavigateTo(AppPage.Yahoo, new(Url: url));
            return;
        }

        // YouTube URLの判定
        if (YouTubeUrlParser.GetVideoInfo(url) is not null)
        {
            _navigationService.NavigateTo(AppPage.YouTube, new(Url: url));
            return;
        }

        // 解析不能時のエラー記録
        AppLog.Error($"処理可能なURLではありませんでした。{url}");
    }

    /// <summary>
    /// 通知ペイロードの解析および指定ページへの遷移実行
    /// </summary>
    private void NavigateByPayload(string payload)
    {
        try
        {
            var navInfo = JsonSerializer.Deserialize<NavigationPayload>(payload);
            if (navInfo is not null)
            {
                var parameters = navInfo.Id.HasValue ? new NavigationParameters(navInfo.Id.Value) : null;
                _navigationService.NavigateTo(navInfo.Page, parameters);
            }
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "通知ナビゲーション失敗");
        }
    }

    /// <summary>
    /// イベント購読の解除およびリソースの解放
    /// </summary>
    public void Dispose()
    {
        _deepLinkState.OnDeepLinkReceivedAsync -= OnDeepLinkReceivedAsync;
        GC.SuppressFinalize(this);
    }
}
