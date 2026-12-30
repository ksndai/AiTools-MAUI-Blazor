using Android.App;
using Android.Content;
using Android.OS;
using AndroidApplication = Android.App.Application;
using AndroidContext = Android.Content.Context;

namespace AiTools.Platforms.Android.Services;

/// <summary>
/// Androidプラットフォームにおけるローカル通知の送信および管理機能の提供
/// </summary>
public class LocalNotificationService : ILocalNotificationService
{
    /// <summary>
    /// 通知ID採番カウンタ（固定ID帯との衝突を避けるため10000以降を採番）
    /// </summary>
    private static int _nextNotificationId = 10000;

    /// <summary>
    /// アプリケーションの背景状態管理用インスタンス
    /// </summary>
    private readonly IUiStateService _uiState;

    /// <summary>
    /// Androidアプリケーションコンテキスト
    /// </summary>
    private readonly AndroidContext _context;

    /// <summary>
    /// システム通知管理マネージャ
    /// </summary>
    private readonly NotificationManager _notificationManager;

    /// <summary>
    /// サービスの初期化および依存コンポーネントの解決
    /// </summary>
    public LocalNotificationService(IUiStateService uiState)
    {
        _uiState = uiState;
        _context = AndroidApplication.Context;
        _notificationManager = (NotificationManager)_context.GetSystemService(AndroidContext.NotificationService)!;
    }

    /// <summary>
    /// 指定されたパラメータに基づく通知の即時送出
    /// </summary>
    public async Task ShowNowAsync(string title, string message, int id, NotificationOptions? options = null)
    {
        var powerManager = (PowerManager?)_context.GetSystemService(AndroidContext.PowerService);
        bool isScreenOff = powerManager is { IsInteractive: false };

        // アプリケーションの状態に基づく表示可否の判定
        if (!_uiState.IsInBackground && !isScreenOff)
        {
            return;
        }

        try
        {
            // オプション情報の補完
            options ??= new NotificationOptions();

            string channelId = id.ToString();
            int notificationId = ++_nextNotificationId;

            // 通知タップ時の画面遷移およびデータ連携用インテントの構成
            var intent = new Intent(_context, typeof(MainActivity));
            if (!string.IsNullOrEmpty(options.Payload))
            {
                intent.PutExtra(NotificationPayload.Payload, options.Payload);
            }
            intent.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);

            // ペンディングインテントの生成
            var pendingIntent = PendingIntent.GetActivity(
                _context,
                notificationId,
                intent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

            // 表示アイコンの解決
            int iconResId = GetIconIdFromType(options.IconType);

            var notification = new Notification.Builder(_context, channelId)
                .SetContentTitle(title)
                .SetContentText(message)
                .SetStyle(new Notification.BigTextStyle().BigText(message))
                .SetSmallIcon(iconResId)
                .SetContentIntent(pendingIntent)
                .SetOnlyAlertOnce(true)
                .SetAutoCancel(true)
                .Build();

            _notificationManager.Notify(notificationId, notification);
        }
        catch (Exception ex)
        {
            // 通知発行失敗時のエラーログ記録
            AppLog.Error(ex, $"通知の表示に失敗しました。ID: {id}, タイトル: {title}");
        }
    }

    /// <summary>
    /// 特定の通知の取り下げ
    /// </summary>
    public async Task CancelAsync(int id)
    {
        try
        {
            // システムマネージャ経由での通知削除
            _notificationManager.Cancel(id);
        }
        catch (Exception ex)
        {
            // キャンセル処理失敗時のログ記録
            AppLog.Error(ex, $"通知のキャンセルに失敗しました。ID: {id}");
        }
    }

    /// <summary>
    /// 全通知の消去
    /// </summary>
    public async Task ClearAllAsync()
    {
        try
        {
            // 全通知の削除実行
            _notificationManager.CancelAll();
        }
        catch (Exception ex)
        {
            // 全削除処理失敗時のログ記録
            AppLog.Error(ex, "全通知のクリアに失敗しました。");
        }
    }

    /// <summary>
    /// アイコン種別に対応するリソースIDの取得
    /// </summary>
    private static int GetIconIdFromType(NotificationIconType iconType)
    {
        // 定義された列挙型から対応する描画リソースへのマッピング
        return iconType switch
        {
            NotificationIconType.Success => Resource.Drawable.app_check,
            NotificationIconType.Failure => Resource.Drawable.app_error,
            _ => Resource.Drawable.app_notifications,
        };
    }
}