using System.Collections.Concurrent;

namespace AiTools.Tests.Services;

public class WorkflowManagerServiceTests
{
    private sealed class FakeWorkflowNotifier : IWorkflowNotifier
    {
        public event Func<Task>? OnProgressChanged
        {
            add { }
            remove { }
        }

        public event Func<WorkflowResultEventArgs, Task>? OnResultNotified
        {
            add { }
            remove { }
        }

        public IReadOnlyDictionary<WorkflowKey, WorkflowDisplayMessage> DisplayMessages { get; private set; } =
            new Dictionary<WorkflowKey, WorkflowDisplayMessage>();

        public ConcurrentQueue<Dictionary<WorkflowKey, WorkflowDisplayMessage>> DisplayMessageSnapshots { get; } = new();
        public ConcurrentQueue<WorkflowResultEventArgs> Notifications { get; } = new();
        public Exception? NotifyResultException { get; set; }

        public void UpdateDisplayMessages(IReadOnlyDictionary<WorkflowKey, WorkflowDisplayMessage> messages)
        {
            var copy = new Dictionary<WorkflowKey, WorkflowDisplayMessage>(messages);
            DisplayMessages = copy;
            DisplayMessageSnapshots.Enqueue(copy);
        }

        public Task NotifyResultAsync(WorkflowResultEventArgs args)
        {
            if (NotifyResultException is not null)
            {
                throw NotifyResultException;
            }

            Notifications.Enqueue(args);
            return Task.CompletedTask;
        }
    }

    private static (WorkflowManagerService Manager, FakeWorkflowNotifier Notifier) CreateSut()
    {
        var notifier = new FakeWorkflowNotifier();
        var manager = new WorkflowManagerService(notifier);
        return (manager, notifier);
    }

    [Fact]
    public async Task ExecuteAsync_NormalCompletion_ManagesLifecycleProgressAndNotifiesSuccess()
    {
        var id = Guid.NewGuid();
        var key = new WorkflowKey(id, TaskType.Summary, AppPage.Yahoo);
        var (manager, notifier) = CreateSut();

        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowFinish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        int runningChangedCount = 0;
        var updatedIds = new ConcurrentQueue<Guid>();
        manager.OnRunningChanged += () =>
        {
            Interlocked.Increment(ref runningChangedCount);
            return Task.CompletedTask;
        };
        manager.OnDataUpdated += updatedId =>
        {
            updatedIds.Enqueue(updatedId);
            return Task.CompletedTask;
        };

        var task = manager.ExecuteAsync(key, "要約生成", "とても長いテスト記事タイトル12345", async (ctx, _) =>
        {
            await ctx.NotifyDataUpdatedAsync();
            await ctx.ReportProgressAsync("AI通信中");
            started.TrySetResult();
            await allowFinish.Task;
        });
        await started.Task;

        Assert.True(manager.HasAnyActiveWorkflows());
        Assert.True(manager.HasActiveWorkflow(id));
        Assert.True(manager.IsWorkflowRunning(key));
        Assert.False(manager.IsWorkflowRunning(key with { Page = AppPage.YouTube }));
        Assert.False(manager.IsWorkflowRunning(key with { TaskType = TaskType.Podcast }));
        Assert.Single(manager.GetActiveWorkflowIds(), id);
        Assert.Single(updatedIds, id);

        Assert.True(notifier.DisplayMessages.TryGetValue(key, out var progressMsg));
        Assert.Equal("「とても長いテスト記事...」要約生成: AI通信中", progressMsg.Message);
        Assert.Equal(TaskType.Summary, progressMsg.StepTaskType);

        allowFinish.SetResult();
        await task;

        Assert.False(manager.HasAnyActiveWorkflows());
        Assert.False(manager.HasActiveWorkflow(id));
        Assert.False(manager.IsWorkflowRunning(key));
        Assert.Empty(manager.GetActiveWorkflowIds());
        Assert.Empty(notifier.DisplayMessages);
        Assert.Equal(2, runningChangedCount);

        var notification = Assert.Single(notifier.Notifications);
        Assert.Equal(WorkflowResultType.Success, notification.ResultType);
        Assert.Equal("「とても長いテスト記事...」要約生成完了", notification.Message);
        Assert.Equal(key, notification.Key);
    }

    [Fact]
    public async Task ExecuteAsync_DuplicateHistoryId_RejectsSecondExecution()
    {
        var id = Guid.NewGuid();
        var firstKey = new WorkflowKey(id, TaskType.Summary, AppPage.Yahoo);
        var duplicateKey = new WorkflowKey(id, TaskType.Podcast, AppPage.Yahoo);
        var (manager, notifier) = CreateSut();

        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowFinish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int executionCount = 0;

        var firstTask = manager.ExecuteAsync(firstKey, "要約生成", null, async (_, _) =>
        {
            Interlocked.Increment(ref executionCount);
            started.TrySetResult();
            await allowFinish.Task;
        });
        await started.Task;

        await manager.ExecuteAsync(duplicateKey, "ポッドキャスト生成", null, (_, _) =>
        {
            Interlocked.Increment(ref executionCount);
            return Task.CompletedTask;
        });
        Assert.Equal(1, executionCount);

        allowFinish.SetResult();
        await firstTask;

        Assert.Single(notifier.Notifications);
    }

    [Fact]
    public async Task ExecuteAsync_DifferentHistoryIds_RunConcurrently()
    {
        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        var key1 = new WorkflowKey(id1, TaskType.Summary, AppPage.Yahoo);
        var key2 = new WorkflowKey(id2, TaskType.Summary, AppPage.YouTube);
        var (manager, notifier) = CreateSut();

        var started1 = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started2 = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowFinish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var t1 = manager.ExecuteAsync(key1, "要約生成", null, async (_, _) =>
        {
            started1.TrySetResult();
            await allowFinish.Task;
        });
        var t2 = manager.ExecuteAsync(key2, "要約生成", null, async (_, _) =>
        {
            started2.TrySetResult();
            await allowFinish.Task;
        });
        await Task.WhenAll(started1.Task, started2.Task);

        var activeIds = manager.GetActiveWorkflowIds();
        Assert.Equal(2, activeIds.Count);
        Assert.Contains(id1, activeIds);
        Assert.Contains(id2, activeIds);

        allowFinish.SetResult();
        await Task.WhenAll(t1, t2);

        Assert.False(manager.HasAnyActiveWorkflows());
        Assert.Equal(2, notifier.Notifications.Count);
    }

    [Fact]
    public async Task ExecuteAsync_EnterStepAndSetTitle_UpdatesProgressAndNotifiesWhenTaskTypeChanges()
    {
        var id = Guid.NewGuid();
        var rootKey = new WorkflowKey(id, TaskType.Summary, AppPage.Yahoo);
        var audioKey = new WorkflowKey(id, TaskType.SummaryAudio, AppPage.Yahoo);
        var (manager, notifier) = CreateSut();

        var stepEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowSameTaskStep = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sameTaskStepEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowFinish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        int runningChangedCount = 0;
        manager.OnRunningChanged += () =>
        {
            Interlocked.Increment(ref runningChangedCount);
            return Task.CompletedTask;
        };

        var task = manager.ExecuteAsync(rootKey, "要約生成", null, async (ctx, _) =>
        {
            ctx.SetTitle("取得済みタイトル");
            await ctx.EnterStepAsync(TaskType.SummaryAudio, "音声生成");
            await ctx.ReportProgressAsync("合成中");
            stepEntered.TrySetResult();
            await allowSameTaskStep.Task;

            await ctx.EnterStepAsync(TaskType.SummaryAudio, "音声圧縮");
            sameTaskStepEntered.TrySetResult();
            await allowFinish.Task;
        });
        await stepEntered.Task;

        Assert.True(manager.IsWorkflowRunning(rootKey));
        Assert.True(manager.IsWorkflowRunning(audioKey));
        Assert.Equal("「取得済みタイトル」音声生成: 合成中", notifier.DisplayMessages[rootKey].Message);
        Assert.Equal(TaskType.SummaryAudio, notifier.DisplayMessages[rootKey].StepTaskType);
        Assert.Equal(2, runningChangedCount);

        allowSameTaskStep.SetResult();
        await sameTaskStepEntered.Task;

        Assert.Equal("「取得済みタイトル」音声圧縮中...", notifier.DisplayMessages[rootKey].Message);
        Assert.Equal(TaskType.SummaryAudio, notifier.DisplayMessages[rootKey].StepTaskType);
        Assert.Equal(2, runningChangedCount);

        allowFinish.SetResult();
        await task;

        Assert.Equal(3, runningChangedCount);

        var notification = Assert.Single(notifier.Notifications);
        Assert.Equal(WorkflowResultType.Success, notification.ResultType);
        Assert.Equal("「取得済みタイトル」要約生成完了", notification.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WhenCancelledByUser_CleansUpAndNotifiesInfo()
    {
        var id = Guid.NewGuid();
        var key = new WorkflowKey(id, TaskType.Summary, AppPage.Yahoo);
        var (manager, notifier) = CreateSut();

        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = manager.ExecuteAsync(key, "要約生成", "短いタイトル", async (_, ct) =>
        {
            started.TrySetResult();
            await Task.Delay(Timeout.Infinite, ct);
        });
        await started.Task;

        manager.CancelWorkflow(id);
        await task;

        Assert.False(manager.HasActiveWorkflow(id));

        var notification = Assert.Single(notifier.Notifications);
        Assert.Equal(WorkflowResultType.Info, notification.ResultType);
        Assert.Equal("「短いタイトル」要約生成キャンセル", notification.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WhenOperationCanceledExternally_NotifiesTimeoutError()
    {
        var id = Guid.NewGuid();
        var key = new WorkflowKey(id, TaskType.Summary, AppPage.YouTube);
        var (manager, notifier) = CreateSut();

        await manager.ExecuteAsync(key, "要約生成", "動画", (_, _) =>
            throw new TaskCanceledException("HttpClient timeout"));

        Assert.False(manager.HasActiveWorkflow(id));

        var notification = Assert.Single(notifier.Notifications);
        Assert.Equal(WorkflowResultType.Error, notification.ResultType);
        Assert.StartsWith("「動画」", notification.Message);
        Assert.Contains("タイムアウト", notification.Message);
    }

    [Fact]
    public async Task ExecuteAsync_WhenWorkThrowsException_CleansUpAndAllowsRetry()
    {
        var id = Guid.NewGuid();
        var key = new WorkflowKey(id, TaskType.Podcast, AppPage.Yahoo);
        var (manager, notifier) = CreateSut();

        await manager.ExecuteAsync(key, "ポッドキャスト生成", "記事A", (_, _) =>
            throw new InvalidOperationException("APIエラー"));

        Assert.False(manager.HasActiveWorkflow(id));
        Assert.Empty(notifier.DisplayMessages);

        var failedNotification = Assert.Single(notifier.Notifications);
        Assert.Equal(WorkflowResultType.Error, failedNotification.ResultType);
        Assert.Equal("「記事A」ポッドキャスト生成失敗: APIエラー", failedNotification.Message);

        // 異常終了後も実行中エントリが解放されており、同じ ID で再実行できる
        await manager.ExecuteAsync(key, "ポッドキャスト生成", "記事A", (_, _) => Task.CompletedTask);

        Assert.Equal(2, notifier.Notifications.Count);
        Assert.Equal(WorkflowResultType.Success, notifier.Notifications.Last().ResultType);
    }

    [Fact]
    public async Task CancelAllWorkflows_CancelsAllRunningWorkflows()
    {
        var key1 = new WorkflowKey(Guid.NewGuid(), TaskType.Summary, AppPage.Yahoo);
        var key2 = new WorkflowKey(Guid.NewGuid(), TaskType.Podcast, AppPage.YouTube);
        var (manager, notifier) = CreateSut();

        var started1 = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started2 = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var t1 = manager.ExecuteAsync(key1, "処理", null, async (_, ct) =>
        {
            started1.TrySetResult();
            await Task.Delay(Timeout.Infinite, ct);
        });
        var t2 = manager.ExecuteAsync(key2, "処理", null, async (_, ct) =>
        {
            started2.TrySetResult();
            await Task.Delay(Timeout.Infinite, ct);
        });
        await Task.WhenAll(started1.Task, started2.Task);

        manager.CancelAllWorkflows();
        await Task.WhenAll(t1, t2);

        Assert.False(manager.HasAnyActiveWorkflows());
        Assert.Equal(2, notifier.Notifications.Count);
        Assert.All(notifier.Notifications, n => Assert.Equal(WorkflowResultType.Info, n.ResultType));
    }

    [Fact]
    public async Task Dispose_CancelsRunningWorkflowsAndClearsActiveState()
    {
        var key = new WorkflowKey(Guid.NewGuid(), TaskType.Summary, AppPage.Yahoo);
        var (manager, _) = CreateSut();

        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = manager.ExecuteAsync(key, "処理", null, async (_, ct) =>
        {
            started.TrySetResult();
            try
            {
                await Task.Delay(Timeout.Infinite, ct);
            }
            catch (OperationCanceledException)
            {
                cancelled.TrySetResult();
                throw;
            }
        });
        await started.Task;

        manager.Dispose();

        Assert.False(manager.HasAnyActiveWorkflows());
        await cancelled.Task;
        await task;
    }

    [Fact]
    public async Task ExecuteAsync_UnchangedStepTitleOrMessage_DoesNotPublishRedundantProgressUpdates()
    {
        var id = Guid.NewGuid();
        var key = new WorkflowKey(id, TaskType.Summary, AppPage.Yahoo);
        var (manager, notifier) = CreateSut();

        await manager.ExecuteAsync(key, "要約生成", "初期タイトル", async (ctx, _) =>
        {
            ctx.SetTitle("初期タイトル");
            await ctx.EnterStepAsync(TaskType.Summary, "要約生成");
            await ctx.ReportProgressAsync(string.Empty);

            await ctx.ReportProgressAsync("AI通信中");
            await ctx.ReportProgressAsync("AI通信中");

            ctx.SetTitle("更新後タイトル");
            ctx.SetTitle("更新後タイトル");
        });

        // 開始(1) + AI通信中(1) + 更新後タイトル(1) + 終了時クリア(1) = 4回のみ
        Assert.Equal(4, notifier.DisplayMessageSnapshots.Count);
    }

    [Fact]
    public async Task ExecuteAsync_WhenNotifierOrEventThrows_DoesNotCrashAndCleansUp()
    {
        var id = Guid.NewGuid();
        var key = new WorkflowKey(id, TaskType.Summary, AppPage.Yahoo);
        var (manager, notifier) = CreateSut();

        manager.OnRunningChanged += () => throw new InvalidOperationException("UIイベント失敗");
        manager.OnDataUpdated += _ => throw new InvalidOperationException("データ更新イベント失敗");
        notifier.NotifyResultException = new InvalidOperationException("通知失敗");

        await manager.ExecuteAsync(key, "要約生成", "例外耐性テスト", (ctx, _) => ctx.NotifyDataUpdatedAsync());

        Assert.False(manager.HasActiveWorkflow(id));
    }
}
