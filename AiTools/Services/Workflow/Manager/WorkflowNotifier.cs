namespace AiTools.Services.Workflow.Manager;

/// <summary>
/// ワークフローの進捗および完了通知の管理インターフェース
/// </summary>
public interface IWorkflowNotifier
{
    /// <summary>
    /// 進捗状態変更時のイベント
    /// </summary>
    event Func<Task>? OnProgressChanged;

    /// <summary>
    /// 実行結果確定時のイベント
    /// </summary>
    event Func<WorkflowResultEventArgs, Task>? OnResultNotified;

    /// <summary>
    /// 画面表示用の階層化メッセージ群
    /// </summary>
    IReadOnlyDictionary<WorkflowKey, WorkflowDisplayMessage> DisplayMessages { get; }

    /// <summary>
    /// 表示メッセージ群の更新およびスロットリング通知の要求
    /// </summary>
    void UpdateDisplayMessages(IReadOnlyDictionary<WorkflowKey, WorkflowDisplayMessage> messages);

    /// <summary>
    /// 順序制御を伴う実行結果のシリアル通知
    /// </summary>
    Task NotifyResultSerializedAsync(WorkflowResultEventArgs args, string prefix);
}

/// <summary>
/// ワークフローの進捗スロットリングおよび結果通知の順序制御クラス
/// </summary>
public class WorkflowNotifier(
    ILocalNotificationService osNotificationService) : IWorkflowNotifier
{
    /// <summary>
    /// 進捗通知の負荷抑制のための待機時間
    /// </summary>
    const int ProgressThrottleDelayMs = 300;

    /// <summary>
    /// 通知の連続発生を抑制するための待機時間
    /// </summary>
    const int ResultNotificationDelayMs = 500;

    /// <summary>
    /// 通知の重複や追い越しを防止するための直列化セマフォ
    /// </summary>
    private readonly SemaphoreSlim _resultSemaphore = new(1, 1);

    /// <summary>
    /// 進捗通知の二重実行を防止する状態フラグ
    /// </summary>
    private bool _isNotifyingProgress = false;

    /// <summary>
    /// 処理中に発生した更新要求の保留状態を示すフラグ
    /// </summary>
    private bool _needsAnotherProgressUpdate = false;

    /// <summary>
    /// 通知状態操作の排他制御用ロックオブジェクト
    /// </summary>
    private readonly Lock _progressLock = new();

    /// <summary>
    /// 画面表示用の階層化メッセージ群
    /// </summary>
    public IReadOnlyDictionary<WorkflowKey, WorkflowDisplayMessage> DisplayMessages { get; private set; } =
        new Dictionary<WorkflowKey, WorkflowDisplayMessage>();

    /// <summary>
    /// 進捗状態変更時のイベント
    /// </summary>
    public event Func<Task>? OnProgressChanged;

    /// <summary>
    /// 実行結果確定時のイベント
    /// </summary>
    public event Func<WorkflowResultEventArgs, Task>? OnResultNotified;

    /// <summary>
    /// 表示メッセージ群の更新およびスロットリング通知の要求
    /// </summary>
    public void UpdateDisplayMessages(IReadOnlyDictionary<WorkflowKey, WorkflowDisplayMessage> messages)
    {
        // 表示メッセージ群の保持
        DisplayMessages = messages;

        // 進捗スロットリング処理の非同期呼び出し（待機で呼び出し元をブロックしない）
        _ = NotifyProgressThrottledAsync();
    }

    /// <summary>
    /// 更新頻度の最適化を目的とした進捗通知の遅延実行
    /// </summary>
    private async Task NotifyProgressThrottledAsync()
    {
        // 処理状態の排他チェックとフラグ設定
        lock (_progressLock)
        {
            if (_isNotifyingProgress)
            {
                _needsAnotherProgressUpdate = true;
                return;
            }

            _isNotifyingProgress = true;
        }

        try
        {
            // 進捗変更イベントの発行
            await OnProgressChanged.InvokeEventSafelyAsync();

            // スロットリング制御のための一定時間待機
            await Task.Delay(ProgressThrottleDelayMs);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "進捗通知の送信中にエラーが発生しました。");
        }
        finally
        {
            bool triggerAgain = false;

            // 保留された更新要求の確認と状態リセット
            lock (_progressLock)
            {
                _isNotifyingProgress = false;

                if (_needsAnotherProgressUpdate)
                {
                    _needsAnotherProgressUpdate = false;
                    triggerAgain = true;
                }
            }

            // 保留要求が存在する場合の再帰的非同期呼び出し
            if (triggerAgain)
            {
                _ = NotifyProgressThrottledAsync();
            }
        }
    }

    /// <summary>
    /// セマフォを用いた実行結果の排他的かつ順次的な通知処理
    /// </summary>
    public async Task NotifyResultSerializedAsync(WorkflowResultEventArgs args, string prefix)
    {
        // 通知処理の排他ロック取得
        await _resultSemaphore.WaitAsync();

        try
        {
            // 送信用イベント引数の構築
            var finalArgs = new WorkflowResultEventArgs(
                args.ResultType,
                $"{prefix}{args.Message}",
                args.Key);

            // 成功時のOS通知送信
            if (args.ResultType == WorkflowResultType.Success)
            {
                await osNotificationService.ShowNowAsync(
                    "完了",
                    $"{prefix}{args.Message}",
                    NotificationIds.WorkflowResultId,
                    new NotificationOptions { IconType = NotificationIconType.Success, Payload = CreatePayload(args.Key) });
            }
            // 失敗時のOS通知送信
            else if (args.ResultType == WorkflowResultType.Error)
            {
                await osNotificationService.ShowNowAsync(
                    "失敗",
                    $"{prefix}{args.Message}",
                    NotificationIds.WorkflowResultId,
                    new NotificationOptions { IconType = NotificationIconType.Failure, Payload = CreatePayload(args.Key) });
            }

            // 登録ハンドラへの結果通知発行
            await OnResultNotified.InvokeEventSafelyAsync(finalArgs);

            // 通知間隔確保のための待機
            await Task.Delay(ResultNotificationDelayMs);
        }
        finally
        {
            // 排他ロックの解放
            _resultSemaphore.Release();
        }
    }

    /// <summary>
    /// OS通知からアプリケーションへの遷移用ペイロードデータの作成
    /// </summary>
    private static string CreatePayload(WorkflowKey key)
    {
        // ペイロードオブジェクトのシリアライズ
        return JsonSerializer.Serialize(new NavigationPayload(key));
    }
}