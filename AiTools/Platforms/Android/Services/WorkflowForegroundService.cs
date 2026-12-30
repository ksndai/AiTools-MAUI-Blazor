using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace AiTools.Platforms.Android.Services;

/// <summary>
/// ワークフロー実行状態の単一通知表示およびフォアグラウンドサービス制御
/// </summary>
[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeDataSync)]
public class WorkflowForegroundService : Service
{
    /// <summary>
    /// ワークフロー通知サービス
    /// </summary>
    private IWorkflowNotifier? _workflowNotification;

    /// <summary>
    /// システム通知マネージャー
    /// </summary>
    private NotificationManager? _notificationManager;

    /// <summary>
    /// システムロックマネージャー
    /// </summary>
    private AndroidSystemLockManager? _lockManager;

    /// <summary>
    /// 通知更新・サービス停止の排他制御用ロック
    /// </summary>
    private readonly Lock _stateLock = new();

    /// <summary>
    /// フォアグラウンド実行フラグ
    /// </summary>
    private bool _isServiceInForeground;

    /// <summary>
    /// サービス破棄フラグ
    /// </summary>
    private bool _isDestroyed;

    /// <summary>
    /// 固定の進捗通知ID
    /// </summary>
    private const int NotificationId = NotificationIds.WorkflowExecutionId;

    /// <summary>
    /// サービスの初期化
    /// </summary>
    public override void OnCreate()
    {
        base.OnCreate();

        _notificationManager = GetSystemService(NotificationService) as NotificationManager;
        _workflowNotification = ServiceHelper.GetService<IWorkflowNotifier>();
        _lockManager = new AndroidSystemLockManager(ApplicationContext!);

        _workflowNotification?.OnProgressChanged += OnWorkflowMsgChanged;
    }

    /// <summary>
    /// ワークフロー進捗変更時の更新処理
    /// </summary>
    private Task OnWorkflowMsgChanged()
    {
        UpdateNotificationState();
        return Task.CompletedTask;
    }

    /// <summary>
    /// サービス開始コマンド受信時の処理
    /// </summary>
    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        UpdateNotificationState();
        return StartCommandResult.NotSticky;
    }

    /// <summary>
    /// ワークフロー稼働状況に応じた単一通知の表示制御
    /// </summary>
    private void UpdateNotificationState()
    {
        lock (_stateLock)
        {
            if (_isDestroyed)
            {
                return;
            }

            try
            {
                var runningWorkflows = _workflowNotification?.DisplayMessages;

                // 実行中のワークフローが存在しない場合はサービスを停止
                if (runningWorkflows is null || runningWorkflows.Count == 0)
                {
                    if (!_isServiceInForeground)
                    {
                        // StartForegroundService 呼び出し直後に処理終了した場合の要件対策
                        var dummy = ForegroundServiceHelper.CreateDummyNotification(this, NotificationId.ToString());
                        StartForeground(NotificationId, dummy, ForegroundService.TypeDataSync);
                    }

                    StopServiceSafe();
                    return;
                }

                _lockManager?.Acquire();

                var notification = BuildNotification(runningWorkflows);
                if (!_isServiceInForeground)
                {
                    StartForeground(NotificationId, notification, ForegroundService.TypeDataSync);
                    _isServiceInForeground = true;
                }
                else
                {
                    _notificationManager?.Notify(NotificationId, notification);
                }
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "通知状態の更新中にエラーが発生しました。");
            }
        }
    }

    private Notification BuildNotification(IReadOnlyDictionary<WorkflowKey, WorkflowDisplayMessage> runningWorkflows)
    {
        string title;
        string messageBody;
        string shortCriticalText;
        NavigationPayload navigationPayload;

        if (runningWorkflows.Count == 1)
        {
            var (key, progress) = runningWorkflows.First();
            var (typeName, _) = TaskTypeDisplayHelper.GetDisplayInfo(key.TaskType);
            title = $"{typeName}処理中";
            messageBody = progress.Message;
            shortCriticalText = GetShortCriticalText(progress.StepTaskType);
            navigationPayload = new NavigationPayload(key.Page, key.Id);
        }
        else
        {
            title = $"処理中 ({runningWorkflows.Count}件)";
            messageBody = string.Join("\n", runningWorkflows.Values.Select(v => $"・{v.Message}"));
            shortCriticalText = $"{runningWorkflows.Count}件処理";
            navigationPayload = new NavigationPayload(AppPage.History);
        }

        var intent = new Intent(this, typeof(MainActivity));
        intent.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);
        intent.PutExtra(NotificationPayload.Payload, JsonSerializer.Serialize(navigationPayload));

        var pendingIntent = PendingIntent.GetActivity(
            this,
            NotificationId,
            intent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        return new Notification.Builder(this, NotificationId.ToString())
            .SetContentTitle(title)
            .SetContentText(messageBody)
            .SetStyle(new Notification.BigTextStyle().BigText(messageBody))
            .SetSmallIcon(Resource.Drawable.app_memory)
            .SetContentIntent(pendingIntent)
            .SetOngoing(true)
            .SetOnlyAlertOnce(true)
            .SetForegroundServiceBehavior((int)NotificationForegroundService.Immediate)
            .SetRequestPromotedOngoing(true)
            .SetShortCriticalText(shortCriticalText)
            .Build();
    }

    private static string GetShortCriticalText(TaskType taskType) => taskType switch
    {
        TaskType.Summary => "要約中",
        TaskType.CommentAnalysis => "考察中",
        TaskType.Podcast => "台本中",
        TaskType.SummaryAudio or TaskType.CommentAnalysisAudio or TaskType.PodcastAudio or TaskType.SpeechAudio => "音声化",
        TaskType.GetContent => "取得中",
        _ => "処理中",
    };

    /// <summary>
    /// 安全なサービスの停止およびリソースのクリーンアップ
    /// </summary>
    private void StopServiceSafe()
    {
        try
        {
            StopForeground(StopForegroundFlags.Remove);
            _notificationManager?.Cancel(NotificationId);
            _isServiceInForeground = false;
            _lockManager?.Release();
            StopSelf();
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "サービスの停止処理中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// フォアグラウンドサービスの実行時間上限到達時のタイムアウト処理
    /// </summary>
    public override void OnTimeout(int startId, ForegroundService fgsType)
    {
        base.OnTimeout(startId, fgsType);
        AppLog.Warning($"{nameof(WorkflowForegroundService)} がタイムアウトしました (startId: {startId}, fgsType: {fgsType})。");

        lock (_stateLock)
        {
            StopServiceSafe();
        }
    }

    /// <summary>
    /// サービス破棄時の後処理
    /// </summary>
    public override void OnDestroy()
    {
        lock (_stateLock)
        {
            _isDestroyed = true;
            _workflowNotification?.OnProgressChanged -= OnWorkflowMsgChanged;
            _lockManager?.Dispose();
            _lockManager = null;
            StopServiceSafe();
        }

        base.OnDestroy();
    }

    /// <summary>
    /// バインド操作の定義
    /// </summary>
    public override IBinder? OnBind(Intent? intent) => null;
}
