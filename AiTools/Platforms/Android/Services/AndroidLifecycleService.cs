using Android.App;
using Android.Content;
using Android.OS;
using AndroidProcess = Android.OS.Process;

namespace AiTools.Platforms.Android.Services;

/// <summary>
/// アプリケーションのライフサイクルおよび終了処理の管理
/// </summary>
[Service(Exported = false)]
public class AndroidLifecycleService : Service
{
    /// <summary>
    /// サービスへのバインド要求時の処理
    /// </summary>
    public override IBinder? OnBind(Intent? intent)
    {
        return null;
    }

    /// <summary>
    /// サービス開始要求の制御
    /// </summary>
    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        // サービスの常駐設定の返却
        return StartCommandResult.Sticky;
    }

    /// <summary>
    /// タスク削除時のリソース解放および終了処理の実行
    /// </summary>
    public override void OnTaskRemoved(Intent? rootIntent)
    {
        // シャットダウン処理
        ServiceHelper.GetService<IAppShutdownService>()?.ShutdownAsync().Wait(TimeSpan.FromSeconds(3));

        // サービスの停止および破棄
        base.OnTaskRemoved(rootIntent);
        StopSelf();

        // 自プロセスの終了
        AndroidProcess.KillProcess(AndroidProcess.MyPid());
    }
}