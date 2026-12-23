using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using Android.Content.PM;

namespace AiTools.Platforms.Android.Services;

/// <summary>
/// ワークフロー実行状態の通知領域表示およびフォアグラウンドサービス制御
/// </summary>
[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeDataSync)]
public class WorkflowForegroundService : Service
{
    /// <summary>
    /// ロガー
    /// </summary>
    private ILogger<WorkflowForegroundService>? _logger;

    /// <summary>
    /// ワークフロー通知サービス
    /// </summary>
    private IWorkflowNotifier? _workflowNotification;

    /// <summary>
    /// システム通知マネージャー
    /// </summary>
    private NotificationManager? _notificationManager;

    /// <summary>
    /// フォアグラウンド実行フラグ
    /// </summary>
    private bool _isServiceInForeground = false;

    /// <summary>
    /// 現在のフォアグラウンド通知ID
    /// </summary>
    private int _currentForegroundId = 0;

    /// <summary>
    /// サービス破棄フラグ
    /// </summary>
    private bool _isDestroyed = false;

    /// <summary>
    /// システムロックマネージャー
    /// </summary>
    private AndroidSystemLockManager? _lockManager;

    /// <summary>
    /// アクティブな通知の管理マップ
    /// </summary>
    private readonly Dictionary<WorkflowKey, int> _activeNotifications = [];

    /// <summary>
    /// 規定の通知ID
    /// </summary>
    private static int NotificationId => NotificationIds.WorkflowExecutionId;

    /// <summary>
    /// サービスの初期化
    /// </summary>
    public override void OnCreate()
    {
        base.OnCreate();

        // 依存サービスの取得
        _logger = ServiceHelper.GetService<ILogger<WorkflowForegroundService>>();
        _notificationManager = GetSystemService(NotificationService) as NotificationManager;
        _workflowNotification = ServiceHelper.GetService<IWorkflowNotifier>();

        // システムロックマネージャーの初期化
        _lockManager = new AndroidSystemLockManager(ApplicationContext!, _logger);

        // 進捗変更イベントの購読
        _workflowNotification?.OnProgressChanged += OnWorkflowMsgChanged;
    }

    /// <summary>
    /// ワークフロー進捗変更時の更新処理
    /// </summary>
    private async Task OnWorkflowMsgChanged()
    {
        // 通知状態の同期
        UpdateNotificationState();
        await Task.CompletedTask;
    }

    /// <summary>
    /// サービス開始コマンド受信時の処理
    /// </summary>
    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        // 通知の最新化
        UpdateNotificationState();
        return StartCommandResult.NotSticky;
    }

    /// <summary>
    /// ワークフロー稼働状況に応じた通知の表示制御
    /// </summary>
    private void UpdateNotificationState()
    {
        if (_isDestroyed)
        {
            return;
        }

        try
        {
            // 実行中メッセージの取得
            var runningWorkflows = _workflowNotification?.DisplayMessages;

            // 実行中のワークフローが存在しない場合の停止処理
            if (runningWorkflows is null || runningWorkflows.Count == 0)
            {
                if (!_isServiceInForeground)
                {
                    // フォアグラウンド要件を満たすための暫定通知表示
                    var dummy = ForegroundServiceHelper.CreateDummyNotification(this, NotificationId.ToString());
                    StartForeground(NotificationId, dummy, ForegroundService.TypeDataSync);
                }

                StopServiceSafe();
                return;
            }

            // システムロックの取得
            _lockManager?.Acquire();

            // 終了済みワークフローの通知破棄
            CleanupFinishedNotifications(runningWorkflows.Keys);

            // 各ワークフローの通知更新
            bool foregroundAssigned = false;
            foreach (var (key, displayMsg) in runningWorkflows)
            {
                int notificationId = GetDeterministicId(key);
                var notification = BuildNotification(key, displayMsg, notificationId);

                if (!foregroundAssigned)
                {
                    // サービスのフォアグラウンド維持用通知の割り当て
                    AssignForeground(notificationId, notification);
                    foregroundAssigned = true;
                }
                else
                {
                    // 個別通知の更新
                    _notificationManager?.Notify(notificationId, notification);
                }

                _activeNotifications[key] = notificationId;
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "通知状態の更新中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// 非アクティブになったワークフロー通知の削除
    /// </summary>
    private void CleanupFinishedNotifications(IEnumerable<WorkflowKey> activeKeys)
    {
        // 削除対象キーの抽出
        var finishedKeys = _activeNotifications.Keys.Except(activeKeys).ToList();
        foreach (var key in finishedKeys)
        {
            if (_activeNotifications.Remove(key, out int id))
            {
                // 通知の取り消し
                _notificationManager?.Cancel(id);

                // フォアグラウンド管理情報の初期化
                if (id == _currentForegroundId)
                {
                    _isServiceInForeground = false;
                    _currentForegroundId = 0;
                }
            }
        }
    }

    /// <summary>
    /// サービスのフォアグラウンド宣言および通知の紐付け
    /// </summary>
    private void AssignForeground(int id, Notification notification)
    {
        try
        {
            if (!_isServiceInForeground || _currentForegroundId != id)
            {
                // フォアグラウンドサービスの開始
                StartForeground(id, notification, ForegroundService.TypeDataSync);
                _isServiceInForeground = true;
                _currentForegroundId = id;
            }
            else
            {
                // 既存通知の更新
                _notificationManager?.Notify(id, notification);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "フォアグラウンド設定中にエラーが発生しました。ID: {Id}", id);
        }
    }

    /// <summary>
    /// 表示用通知オブジェクトの構築
    /// </summary>
    private Notification BuildNotification(WorkflowKey key, WorkflowDisplayMessage displayMsg, int notificationId)
    {
        try
        {
            var channelId = NotificationId.ToString();

            // インテントとペイロードの構成
            var intent = new Intent(this, typeof(MainActivity));
            intent.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);
            var payload = JsonSerializer.Serialize(new NavigationPayload(key));
            intent.PutExtra(NotificationPayload.Payload, payload);

            // ペンディングインテントの生成
            var pendingIntent = PendingIntent.GetActivity(this, notificationId, intent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

            // 表示テキストの生成
            var (typeName, _) = TaskTypeDisplayHelper.GetDisplayInfo(key.TaskType);
            var messageBody = FormatProgressMessage(displayMsg);

            // 通知ビルド
            return new NotificationCompat.Builder(this, channelId)!
                .SetContentTitle($"{typeName}処理中")!
                .SetContentText(messageBody)!
                .SetStyle(new NotificationCompat.BigTextStyle().BigText(messageBody))!
                .SetSmallIcon(Resource.Drawable.app_memory)!
                .SetContentIntent(pendingIntent)!
                .SetOngoing(true)!
                .SetOnlyAlertOnce(true)!
                .SetForegroundServiceBehavior(NotificationCompat.ForegroundServiceImmediate)!
                .Build()!;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "通知オブジェクトの作成に失敗しました。");
            throw;
        }
    }

    /// <summary>
    /// メッセージリストの整形
    /// </summary>
    private static string FormatProgressMessage(WorkflowDisplayMessage msg)
    {
        // 階層構造テキストの構築
        var sb = new StringBuilder().AppendLine(msg.ParentMessage);
        foreach (var item in msg.Descendants)
        {
            sb.Append(DisplayTextHelper.GetTreeIndent(item.Level)).AppendLine(item.Message);
        }
        return sb.ToString().TrimEnd();
    }

    /// <summary>
    /// ワークフロー識別子に基づいた一意なIDの生成
    /// </summary>
    private static int GetDeterministicId(WorkflowKey key)
    {
        // ハッシュ値によるID計算
        int hash = HashCode.Combine(key.Id, key.TaskType);
        return (hash & int.MaxValue) % (int.MaxValue - NotificationIds.WorkflowDynamicIdBase) + NotificationIds.WorkflowDynamicIdBase;
    }

    /// <summary>
    /// 安全なサービスの停止およびリソースのクリーンアップ
    /// </summary>
    private void StopServiceSafe()
    {
        try
        {
            // フォアグラウンド状態の解除
            StopForeground(StopForegroundFlags.Remove);

            // 全通知の削除
            foreach (var id in _activeNotifications.Values)
            {
                _notificationManager?.Cancel(id);
            }

            // 内部状態のリセット
            _activeNotifications.Clear();
            _isServiceInForeground = false;

            // システムロックの解放
            _lockManager?.Release();

            // サービスの自己停止
            StopSelf();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "サービスの停止処理中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// サービス破棄時の後処理
    /// </summary>
    public override void OnDestroy()
    {
        _isDestroyed = true;

        // イベント購読の解除
        _workflowNotification?.OnProgressChanged -= OnWorkflowMsgChanged;

        // システムロックの解放と破棄
        _lockManager?.Dispose();
        _lockManager = null;

        // 停止処理の実行
        StopServiceSafe();
        base.OnDestroy();
    }

    /// <summary>
    /// バインド操作の定義
    /// </summary>
    public override IBinder? OnBind(Intent? intent) => null;
}