namespace AiTools.Services;

/// <summary>
/// ディープリンクによるナビゲーション制御のインターフェース
/// </summary>
public interface IDeepLinkHandler : IAsyncDisposable
{
    /// <summary>
    /// 起動時におけるナビゲーション処理の実行
    /// </summary>
    Task HandleStartupNavigationAsync();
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

    /// <summary>
    /// アプリ設定管理サービス
    /// </summary>
    private readonly ISettingsService _settingsService;

    /// <summary>
    /// ログ出力用インスタンス
    /// </summary>
    private readonly ILogger<DeepLinkHandler> _logger;

    /// <summary>
    /// 依存サービスの注入およびイベント購読の開始
    /// </summary>
    public DeepLinkHandler(
        IDeepLinkStateService deepLinkState,
        IAppInitializationService initService,
        IAppNavigationService navigationManager,
        ISettingsService settingsService,
        ILogger<DeepLinkHandler> logger)
    {
        _deepLinkState = deepLinkState;
        _initService = initService;
        _navigationService = navigationManager;
        _settingsService = settingsService;
        _logger = logger;

        // 受信イベントの登録
        _deepLinkState.OnSharedUrlReceivedAsync += HandleSharedUrlReceivedAsync;
        _deepLinkState.OnNavigationPayloadReceivedAsync += HandleNavigationPayloadReceivedAsync;
    }

    /// <summary>
    /// アプリ起動時における保留中の遷移要求または自動遷移の実行
    /// </summary>
    public async Task HandleStartupNavigationAsync()
    {
        // 未初期化状態における処理の破棄
        if (!_initService.IsInitialized)
        {
            return;
        }

        // 通知ペイロードからの遷移優先確認
        var payload = await _deepLinkState.GetPendingNavigationPayloadAsync();
        if (!string.IsNullOrEmpty(payload))
        {
            await CheckForNavigationPayload();
        }
        else
        {
            // 共有URLからの遷移確認
            var shared = await _deepLinkState.GetPendingSharedUrlAsync();
            if (!string.IsNullOrEmpty(shared))
            {
                await CheckForSharedData();
            }
        }
    }

    /// <summary>
    /// 共有URL受信イベントのハンドリング
    /// </summary>
    private async Task HandleSharedUrlReceivedAsync()
    {
        // 初期化状態に応じた遷移実行またはデータの破棄
        if (!_initService.IsInitialized)
        {
            await _deepLinkState.SetPendingSharedUrlAsync(string.Empty);
            return;
        }
        await CheckForSharedData();
    }

    /// <summary>
    /// 通知ペイロード受信イベントのハンドリング
    /// </summary>
    private async Task HandleNavigationPayloadReceivedAsync()
    {
        await CheckForNavigationPayload();
    }

    /// <summary>
    /// 共有URLの解析および適切なページへの遷移制御
    /// </summary>
    private async Task CheckForSharedData()
    {
        var url = await _deepLinkState.GetPendingSharedUrlAsync();
        await _deepLinkState.SetPendingSharedUrlAsync(string.Empty);

        // 有効なURLに基づく各コンテンツページへの分岐
        if (!string.IsNullOrEmpty(url))
        {
            // YahooニュースURLの判定
            if (YahooNewsUrlValidator.GetValidUrl(url) is not null)
            {
                _navigationService.NavigateTo(AppPage.Yahoo, new(Url: url));
                return;
            }
            // YouTube URLの判定
            else if (YouTubeUrlParser.GetVideoInfo(url) is not null)
            {
                _navigationService.NavigateTo(AppPage.YouTube, new(Url: url));
                return;
            }

            // 解析不能時のエラー記録
            _logger.LogError("処理可能なURLではありませんでした。{url}", url);
        }
    }

    /// <summary>
    /// 通知ペイロードの解析および指定ページへの遷移実行
    /// </summary>
    private async Task CheckForNavigationPayload()
    {
        var payload = await _deepLinkState.GetPendingNavigationPayloadAsync();
        if (string.IsNullOrEmpty(payload))
        {
            return;
        }

        await _deepLinkState.SetPendingNavigationPayloadAsync(string.Empty);

        try
        {
            // ペイロードの復元と遷移の実行
            var navInfo = JsonSerializer.Deserialize<NavigationPayload>(payload);
            if (navInfo is not null)
            {
                _navigationService.NavigateTo(navInfo.Key.Page, new(navInfo.Key.Id));
            }
        }
        catch (Exception ex)
        {
            // デシリアライズ失敗等のエラー記録
            _logger.LogError(ex, "通知ナビゲーション失敗");
        }
    }

    /// <summary>
    /// イベント購読の解除およびリソースの解放
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        // ハンドラの登録解除
        _deepLinkState.OnSharedUrlReceivedAsync -= HandleSharedUrlReceivedAsync;
        _deepLinkState.OnNavigationPayloadReceivedAsync -= HandleNavigationPayloadReceivedAsync;
        GC.SuppressFinalize(this);
    }
}