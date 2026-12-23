using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;

namespace AiTools.Platforms.Windows.Services;

/// <summary>
/// Windows App SDK を利用したローカル通知機能の提供
/// </summary>
public class LocalNotificationService : ILocalNotificationService
{
    /// <summary>
    /// 通知クリック時に実行される外部イベントハンドラ（ウィンドウ前面化用）
    /// </summary>
    public static event Func<Task>? NotificationClicked;

    /// <summary>
    /// アプリケーションのUI状態管理サービス
    /// </summary>
    private readonly IUiStateService _uiState;

    /// <summary>
    /// ディープリンクおよび通知遷移状態管理サービス
    /// </summary>
    private readonly IDeepLinkStateService _deepLinkState;

    /// <summary>
    /// OSの通知機能を制御するマネージャー
    /// </summary>
    private readonly AppNotificationManager _notificationManager;

    /// <summary>
    /// ログ出力用インスタンス
    /// </summary>
    private readonly ILogger<LocalNotificationService> _logger;

    /// <summary>
    /// サービスの初期化および通知マネージャーの登録
    /// </summary>
    public LocalNotificationService(
        IUiStateService uiState,
        IDeepLinkStateService deepLinkState,
        ILogger<LocalNotificationService> logger)
    {
        _uiState = uiState;
        _deepLinkState = deepLinkState;
        _logger = logger;
        _notificationManager = AppNotificationManager.Default;
        _notificationManager.NotificationInvoked += OnNotificationInvoked;

        try
        {
            // システムへの通知機能の登録
            _notificationManager.Register();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Windows 通知マネージャーの登録に失敗しました。");
        }
    }

    /// <summary>
    /// 指定された内容での通知の即時表示
    /// </summary>
    public async Task ShowNowAsync(string title, string message, int id, NotificationOptions? options = null)
    {
        // アプリケーションがバックグラウンド状態でない場合は通知を表示しない
        if (!_uiState.IsInBackground)
        {
            return;
        }

        try
        {
            // 通知オブジェクトの構築と識別子の設定
            var notificationTag = DateTime.Now.Ticks.ToString();
            var notificationBuilder = new AppNotificationBuilder()
                .AddText(title)
                .AddText(message)
                .SetTag(notificationTag);

            // 追加引数が存在する場合のペイロード設定
            if (!string.IsNullOrEmpty(options?.Payload))
            {
                notificationBuilder.AddArgument(NotificationPayload.Payload, options.Payload);
            }

            // 通知の生成とシステムへの発行
            var notification = notificationBuilder.BuildNotification();
            _notificationManager.Show(notification);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "通知の表示に失敗しました。ID: {NotificationId}, タイトル: {Title}", id, title);
        }
    }

    /// <summary>
    /// 特定の識別子を持つ通知の取り消し
    /// </summary>
    public async Task CancelAsync(int id)
    {
        try
        {
            // タグ指定による個別通知の削除
            await _notificationManager.RemoveByTagAsync(id.ToString());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "通知のキャンセルに失敗しました。ID: {NotificationId}", id);
        }
    }

    /// <summary>
    /// アクションセンターに存在する自アプリの全通知の削除
    /// </summary>
    public async Task ClearAllAsync()
    {
        try
        {
            // 全ての通知エントリの一括削除
            await _notificationManager.RemoveAllAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "全通知のクリアに失敗しました。");
        }
    }

    /// <summary>
    /// 通知アクティブ化イベントの受信とハンドラの呼び出し
    /// </summary>
    private void OnNotificationInvoked(AppNotificationManager sender, AppNotificationActivatedEventArgs args)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                // 通知に含まれるペイロード情報の解析と遷移状態の更新
                if (args.Arguments.TryGetValue(NotificationPayload.Payload, out var payload) && !string.IsNullOrEmpty(payload))
                {
                    await _deepLinkState.SetPendingNavigationPayloadAsync(payload);
                    await _deepLinkState.NotifyNavigationPayloadReceivedAsync();
                }

                // 登録済みイベントの非同期実行（ウィンドウ前面化）
                await NotificationClicked.InvokeEventSafelyAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "通知クリック処理でエラーが発生しました。");
            }
        });
    }
}