using Android.App;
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

        // 再生完了通知用のチャネル構成
        var audioCompletedChannel = new NotificationChannel(
            NotificationIds.AudioPlaybackCompletedId.ToString(),
            "再生完了通知",
            NotificationImportance.Low)
        {
            Description = "音声の再生完了を通知します。",
        };

        // システムへのチャネル情報の一括登録
        notificationManager.CreateNotificationChannels(
        [
            executionChannel,
            resultChannel,
            mediaChannel,
            audioCompletedChannel
        ]);
    }
}

/// <summary>
/// フォアグラウンドサービスの補助機能
/// </summary>
public static class ForegroundServiceHelper
{
    public static Notification CreateDummyNotification(Service service, string channelId)
    {
        return new Notification.Builder(service, channelId)
            .SetContentTitle("準備中...")
            .SetSmallIcon(Resource.Drawable.app_notifications)
            .SetCategory(Notification.CategoryService)
            .Build();
    }
}
