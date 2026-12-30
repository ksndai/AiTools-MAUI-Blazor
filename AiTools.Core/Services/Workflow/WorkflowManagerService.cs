namespace AiTools.Core.Services.Workflow;

/// <summary>
/// ワークフロー実行時の進捗報告・ステップ遷移・通知コンテキスト
/// </summary>
public sealed class WorkflowContext(
    Action<string> reportProgress,
    Func<TaskType, string, Task> enterStep,
    Action<string?> updateTitle,
    Func<Task> notifyDataUpdated)
{
    public Task ReportProgressAsync(string message)
    {
        reportProgress(message);
        return Task.CompletedTask;
    }

    public Task EnterStepAsync(TaskType taskType, string processName) => enterStep(taskType, processName);

    public void SetTitle(string? title) => updateTitle(title);

    public Task NotifyDataUpdatedAsync() => notifyDataUpdated();
}

/// <summary>
/// ワークフローの進捗および完了通知の管理インターフェース
/// </summary>
public interface IWorkflowNotifier
{
    event Func<Task>? OnProgressChanged;

    event Func<WorkflowResultEventArgs, Task>? OnResultNotified;

    IReadOnlyDictionary<WorkflowKey, WorkflowDisplayMessage> DisplayMessages { get; }

    void UpdateDisplayMessages(IReadOnlyDictionary<WorkflowKey, WorkflowDisplayMessage> messages);

    Task NotifyResultAsync(WorkflowResultEventArgs args);
}

/// <summary>
/// アプリケーション全体のワークフロー実行管理サービス
/// </summary>
public interface IWorkflowManagerService
{
    /// <summary>
    /// ワークフローの実行中状態（開始・ステップ切替・終了）が変化したときに発行されるイベント
    /// </summary>
    event Func<Task>? OnRunningChanged;

    /// <summary>
    /// ワークフローのデータが永続化されたときに発行される通知イベント（引数は対象履歴ID）
    /// </summary>
    event Func<Guid, Task>? OnDataUpdated;

    bool IsWorkflowRunning(WorkflowKey key);

    bool HasActiveWorkflow(Guid id);

    bool HasAnyActiveWorkflows();

    IReadOnlyCollection<Guid> GetActiveWorkflowIds();

    Task ExecuteAsync(
        WorkflowKey key,
        string processName,
        string? initialTitle,
        Func<WorkflowContext, CancellationToken, Task> work);

    void CancelWorkflow(Guid id);

    void CancelAllWorkflows();
}

/// <summary>
/// ワークフローの実行状態およびライフサイクル管理サービス
/// </summary>
public class WorkflowManagerService(IWorkflowNotifier notifier)
    : IWorkflowManagerService, IDisposable
{
    private sealed record StepState(TaskType TaskType, string ProcessName, string Message);

    private sealed class RunningWorkflow(
        WorkflowKey rootKey,
        string processName,
        string? initialTitle,
        CancellationTokenSource cts)
    {
        public WorkflowKey RootKey { get; } = rootKey;
        public CancellationTokenSource Cts { get; } = cts;

        private volatile StepState _step = new(rootKey.TaskType, processName, string.Empty);
        private volatile string? _title = initialTitle;

        public StepState Step => _step;
        public string? Title => _title;

        public bool SetTitle(string? title)
        {
            if (string.Equals(_title, title, StringComparison.Ordinal))
            {
                return false;
            }

            _title = title;
            return true;
        }

        public bool SetStep(TaskType taskType, string processName)
        {
            var next = new StepState(taskType, processName, string.Empty);
            if (_step == next)
            {
                return false;
            }

            _step = next;
            return true;
        }

        public bool SetMessage(string message)
        {
            var current = _step;
            if (string.Equals(current.Message, message, StringComparison.Ordinal))
            {
                return false;
            }

            _step = current with { Message = message };
            return true;
        }
    }

    // 1履歴につき同時1実行を保証するための実行中マップ
    private readonly ConcurrentDictionary<Guid, RunningWorkflow> _running = new();

    public event Func<Task>? OnRunningChanged;

    public event Func<Guid, Task>? OnDataUpdated;

    public bool IsWorkflowRunning(WorkflowKey key)
    {
        return _running.TryGetValue(key.Id, out var running)
            && running.RootKey.Page == key.Page
            && (running.RootKey.TaskType == key.TaskType || running.Step.TaskType == key.TaskType);
    }

    public bool HasActiveWorkflow(Guid id) => _running.ContainsKey(id);

    public bool HasAnyActiveWorkflows() => !_running.IsEmpty;

    public IReadOnlyCollection<Guid> GetActiveWorkflowIds() => (Guid[])[.. _running.Keys];

    public async Task ExecuteAsync(
        WorkflowKey key,
        string processName,
        string? initialTitle,
        Func<WorkflowContext, CancellationToken, Task> work)
    {
        var cts = new CancellationTokenSource();
        var running = new RunningWorkflow(key, processName, initialTitle, cts);

        if (!_running.TryAdd(key.Id, running))
        {
            cts.Dispose();
            AppLog.Warning($"同一履歴で実行中タスクがあるため重複を拒否しました: {key}");
            return;
        }

        (WorkflowResultType ResultType, string Message)? completionResult = null;

        try
        {
            await NotifyRunningChangedSafeAsync();
            PublishProgressUpdate();

            var context = new WorkflowContext(
                reportProgress: msg =>
                {
                    if (running.SetMessage(msg))
                    {
                        PublishProgressUpdate();
                    }
                },
                enterStep: async (taskType, stepProcessName) =>
                {
                    bool taskTypeChanged = running.Step.TaskType != taskType;
                    if (running.SetStep(taskType, stepProcessName))
                    {
                        PublishProgressUpdate();
                    }

                    if (taskTypeChanged)
                    {
                        await NotifyRunningChangedSafeAsync();
                    }
                },
                updateTitle: title =>
                {
                    if (running.SetTitle(title))
                    {
                        PublishProgressUpdate();
                    }
                },
                notifyDataUpdated: () => NotifyDataUpdatedSafeAsync(key.Id));

            AppLog.Information($"{processName}開始 {key}");
            await Task.Run(() => work(context, cts.Token), cts.Token);
            completionResult = (WorkflowResultType.Success, $"{processName}完了");
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            AppLog.Information($"{processName}キャンセル {key}");
            completionResult = (WorkflowResultType.Info, $"{processName}キャンセル");
        }
        catch (OperationCanceledException ex)
        {
            AppLog.Error(ex, $"{processName}失敗（タイムアウト） {key}");
            completionResult = (WorkflowResultType.Error, $"{processName}失敗: 応答がありません（タイムアウト）");
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, $"{processName}失敗 {key}");
            completionResult = (WorkflowResultType.Error, $"{processName}失敗: {ex.Message}");
        }
        finally
        {
            string titlePrefix = FormatTitlePrefix(running.Title);

            _running.TryRemove(key.Id, out _);
            PublishProgressUpdate();
            await NotifyRunningChangedSafeAsync();
            cts.Dispose();

            if (completionResult is { } result)
            {
                await NotifyResultSafeAsync(
                    new WorkflowResultEventArgs(result.ResultType, $"{titlePrefix}{result.Message}", key));
            }
            AppLog.Information($"{processName}終了 {key}");
        }
    }

    public void CancelWorkflow(Guid id)
    {
        if (_running.TryGetValue(id, out var running))
        {
            SafeCancel(running.Cts);
        }
    }

    public void CancelAllWorkflows()
    {
        foreach (var running in _running.Values)
        {
            SafeCancel(running.Cts);
        }
    }

    private void PublishProgressUpdate()
    {
        var messages = new Dictionary<WorkflowKey, WorkflowDisplayMessage>();

        foreach (var running in _running.Values)
        {
            var step = running.Step;
            string prefix = FormatTitlePrefix(running.Title);
            string body = string.IsNullOrEmpty(step.Message)
                ? $"{step.ProcessName}中..."
                : $"{step.ProcessName}: {step.Message}";

            messages[running.RootKey] = new WorkflowDisplayMessage(step.TaskType, $"{prefix}{body}");
        }

        notifier.UpdateDisplayMessages(messages);
    }

    private static string FormatTitlePrefix(string? title)
    {
        return string.IsNullOrWhiteSpace(title)
            ? string.Empty
            : $"「{MarkdownHelper.ToShortPlainText(title, 10)}」";
    }

    private async Task NotifyRunningChangedSafeAsync()
    {
        try
        {
            await OnRunningChanged.InvokeEventSafelyAsync();
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "ワークフロー実行状態の変更通知に失敗しました。");
        }
    }

    private async Task NotifyDataUpdatedSafeAsync(Guid id)
    {
        try
        {
            await OnDataUpdated.InvokeEventSafelyAsync(id);
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, $"ワークフローデータ更新通知の送信に失敗しました。ID: {id}");
        }
    }

    private async Task NotifyResultSafeAsync(WorkflowResultEventArgs completionEvent)
    {
        try
        {
            await notifier.NotifyResultAsync(completionEvent);
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, $"ワークフロー完了通知の送信に失敗しました。{completionEvent.Key}");
        }
    }

    private static void SafeCancel(CancellationTokenSource cts)
    {
        try
        {
            if (!cts.IsCancellationRequested)
            {
                cts.Cancel();
            }
        }
        catch
        {
            // 破棄済みや競合時の例外抑制
        }
    }

    public void Dispose()
    {
        CancelAllWorkflows();
        _running.Clear();
        GC.SuppressFinalize(this);
    }
}
