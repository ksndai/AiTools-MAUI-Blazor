using Android.App;
using AndroidX.Core.App;
using AndroidContext = Android.Content.Context;

namespace AiTools.Platforms.Android;

/// <summary>
/// 通知チャネルの構築および管理
/// </summary>
public static class NotificationChannelHelper
{
    /// <summary>
    /// 通知カテゴリのシステム登録
    /// </summary>
    public static void CreateAppChannels(AndroidContext context)
    {
        // 通知管理サービスの取得
        var notificationManager = (NotificationManager)context.GetSystemService(AndroidContext.NotificationService)!;
        if (notificationManager is null)
        {
            return;
        }

        // 実行状況通知用のチャネル構成
        var executionChannel = new NotificationChannel(
            NotificationIds.WorkflowExecutionId.ToString(),
            "実行中通知",
            NotificationImportance.Low)
        {
            Description = "バックグラウンドで処理中かどうかを通知します。"
        };

        // 実行結果通知用のチャネル構成
        var resultChannel = new NotificationChannel(
            NotificationIds.WorkflowResultId.ToString(),
            "処理結果通知",
            NotificationImportance.High)
        {
            Description = "処理の実行結果を通知します。",
        };
        resultChannel.SetSound(null, null);
        resultChannel.EnableVibration(true);

        // メディア制御通知用のチャネル構成
        var mediaChannel = new NotificationChannel(
            NotificationIds.AndroidMediaPlaybackId.ToString(),
            "再生コントロール通知",
            NotificationImportance.Low)
        {
            Description = "再生コントロールを通知に表示します。",
        };

        // システムへのチャネル情報の一括登録
        notificationManager.CreateNotificationChannels(
        [
            executionChannel,
            resultChannel,
            mediaChannel
        ]);
    }
}

/// <summary>
/// フォアグラウンドサービスの補助機能
/// </summary>
public static class ForegroundServiceHelper
{
    /// <summary>
    /// サービス初期化用の暫定通知の生成
    /// </summary>
    public static Notification CreateDummyNotification(Service service, string channelId)
    {
        // 通知オブジェクトの構築
        return new NotificationCompat.Builder(service, channelId)
            .SetContentTitle("準備中...")!
            .SetSmallIcon(Resource.Drawable.app_notifications)!
            .SetPriority(NotificationCompat.PriorityMin)!
            .SetCategory(NotificationCompat.CategoryService)!
            .Build()!;
    }
}
