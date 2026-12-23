namespace AiTools.Tests.Services;

public class WorkflowStateServiceTests
{
    private sealed class TestWorkflowState : IPersistableState, ITitledState, IAudioCacheHolder
    {
        public string? Title { get; set; }
        public string? Summary { get; set; }
        public Dictionary<TaskType, Guid> AudioCacheIds { get; set; } = [];

        public int SaveCallCount { get; private set; }
        public Exception? SaveException { get; set; }
        public Func<Task>? OnSaveAsync { get; set; }
        public List<int> AppliedSequence { get; set; } = [];

        public async Task SaveAsync(IServiceProvider sp)
        {
            SaveCallCount++;
            if (OnSaveAsync is not null)
            {
                await OnSaveAsync();
            }
            if (SaveException is not null)
            {
                throw SaveException;
            }
        }
    }

    private static WorkflowStateService CreateService()
    {
        var services = new ServiceCollection().BuildServiceProvider();
        return new WorkflowStateService(services, NullLogger<WorkflowStateService>.Instance);
    }

    [Fact]
    public async Task Register_PersistsInitialState_NotifiesAndReturnsDeepClone()
    {
        var service = CreateService();
        var id = Guid.NewGuid();
        var key = new WorkflowKey(id, TaskType.Summary, AppPage.Yahoo);
        var state = new TestWorkflowState { Title = "テスト記事", Summary = "初期値" };

        var receivedKeys = new List<WorkflowKey>();
        service.OnStateChanged += cmd =>
        {
            receivedKeys.Add(cmd.Key);
            return Task.CompletedTask;
        };

        await service.Register(key, state);

        Assert.Equal(1, state.SaveCallCount);
        Assert.Equal("テスト記事", service.GetTitle(id));
        Assert.Single(receivedKeys, key);

        // Get<T> はディープクローンを返すため、呼び出し側の変更が内部状態に影響しない
        var snapshot = service.Get<TestWorkflowState>(id);
        Assert.NotNull(snapshot);
        snapshot!.Summary = "クローン書き換え";

        var freshSnapshot = service.Get<TestWorkflowState>(id);
        Assert.Equal("初期値", freshSnapshot!.Summary);
    }

    [Fact]
    public async Task Register_WhenInitialSaveFails_RollsBackStateAndRethrows()
    {
        var service = CreateService();
        var id = Guid.NewGuid();
        var key = new WorkflowKey(id, TaskType.Summary, AppPage.Yahoo);
        var state = new TestWorkflowState
        {
            Title = "失敗テスト",
            SaveException = new InvalidOperationException("DB write error")
        };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.Register(key, state));
        Assert.Equal("DB write error", ex.Message);

        // 登録がロールバックされており、Get / GetTitle は null を返しセマフォも残らない
        Assert.Null(service.Get<TestWorkflowState>(id));
        Assert.Null(service.GetTitle(id));
        Assert.Equal(0, service.ActiveSemaphoreCount);
    }

    [Fact]
    public async Task UpdateState_InvalidatesLinkedAudio_PersistsWhenImmediate_AndEmitsCommand()
    {
        var service = CreateService();
        var id = Guid.NewGuid();
        var summaryKey = new WorkflowKey(id, TaskType.Summary, AppPage.Yahoo);
        var podcastAudioId = Guid.NewGuid();

        var state = new TestWorkflowState
        {
            Title = "記事",
            AudioCacheIds = new Dictionary<TaskType, Guid>
            {
                [TaskType.SummaryAudio] = Guid.NewGuid(),
                [TaskType.PodcastAudio] = podcastAudioId
            }
        };

        await service.Register(summaryKey, state);

        var uiState = new TestWorkflowState
        {
            Title = "記事",
            AudioCacheIds = [with(state.AudioCacheIds)]
        };

        service.OnStateChanged += async cmd =>
        {
            await cmd.TryApply(uiState);
        };

        await service.UpdateState<TestWorkflowState>(summaryKey, s =>
        {
            s.Summary = "新しい要約";
            return Task.CompletedTask;
        }, saveImmediately: true);

        Assert.Equal(2, state.SaveCallCount); // Register + UpdateState(saveImmediately: true)

        var updated = service.Get<TestWorkflowState>(id)!;
        Assert.Equal("新しい要約", updated.Summary);
        Assert.False(updated.AudioCacheIds.ContainsKey(TaskType.SummaryAudio));
        Assert.Equal(podcastAudioId, updated.AudioCacheIds[TaskType.PodcastAudio]);

        // UI 側の別インスタンスにも同じ更新と音声無効化が適用されている
        Assert.Equal("新しい要約", uiState.Summary);
        Assert.False(uiState.AudioCacheIds.ContainsKey(TaskType.SummaryAudio));
        Assert.Equal(podcastAudioId, uiState.AudioCacheIds[TaskType.PodcastAudio]);
    }

    [Fact]
    public async Task UpdateState_PropagatesPersistenceException_WithoutSwallowing()
    {
        var service = CreateService();
        var id = Guid.NewGuid();
        var key = new WorkflowKey(id, TaskType.Summary, AppPage.Yahoo);
        var state = new TestWorkflowState { Title = "記事" };

        await service.Register(key, state);
        state.SaveException = new IOException("Disk full");

        var ex = await Assert.ThrowsAsync<IOException>(() =>
            service.UpdateState<TestWorkflowState>(key, s =>
            {
                s.Summary = "保存失敗する要約";
                return Task.CompletedTask;
            }, saveImmediately: true));

        Assert.Equal("Disk full", ex.Message);
    }

    [Fact]
    public async Task UpdateState_PropagatesActionException_WithoutSwallowing()
    {
        var service = CreateService();
        var id = Guid.NewGuid();
        var key = new WorkflowKey(id, TaskType.Summary, AppPage.Yahoo);
        var state = new TestWorkflowState { Title = "記事" };

        await service.Register(key, state);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.UpdateState<TestWorkflowState>(key, _ =>
                throw new InvalidOperationException("Action failed")));

        Assert.Equal("Action failed", ex.Message);
    }

    [Fact]
    public async Task Remove_DeletesStateAndNotifies()
    {
        var service = CreateService();
        var id = Guid.NewGuid();
        var key = new WorkflowKey(id, TaskType.Summary, AppPage.Yahoo);
        await service.Register(key, new TestWorkflowState { Title = "削除対象" });

        int notifyCount = 0;
        service.OnStateChanged += _ =>
        {
            notifyCount++;
            return Task.CompletedTask;
        };

        await service.Remove(key);

        Assert.Null(service.Get<TestWorkflowState>(id));
        Assert.Equal(1, notifyCount);
    }

    [Fact]
    public async Task Register_DoesNotExposeStateUntilInitialSaveCompletes()
    {
        var service = CreateService();
        var id = Guid.NewGuid();
        var key = new WorkflowKey(id, TaskType.Summary, AppPage.Yahoo);

        var saveStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowSaveComplete = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var state = new TestWorkflowState
        {
            Title = "永続化待ち記事",
            OnSaveAsync = async () =>
            {
                saveStarted.SetResult();
                await allowSaveComplete.Task;
            }
        };

        var registerTask = service.Register(key, state);
        await saveStarted.Task;

        // 初回永続化の完了前は未確定状態が外部へ露出しない
        Assert.Null(service.Get<TestWorkflowState>(id));
        Assert.Null(service.GetTitle(id));

        allowSaveComplete.SetResult();
        await registerTask;

        Assert.Equal("永続化待ち記事", service.GetTitle(id));
        Assert.NotNull(service.Get<TestWorkflowState>(id));
    }

    [Fact]
    public async Task UpdateState_SerializesConcurrentUpdatesAndNotificationsInSameOrder()
    {
        var service = CreateService();
        var id = Guid.NewGuid();
        var key = new WorkflowKey(id, TaskType.Summary, AppPage.Yahoo);
        await service.Register(key, new TestWorkflowState { Title = "並行更新テスト" });

        var uiState = new TestWorkflowState { Title = "並行更新テスト" };
        var uiAppliedOrder = new List<int>();
        var firstEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        service.OnStateChanged += async cmd =>
        {
            await cmd.TryApply(uiState);
            if (uiState.AppliedSequence.Count > 0)
            {
                uiAppliedOrder.Add(uiState.AppliedSequence[^1]);
            }
        };

        // 1件目の更新が進行中に2件目の更新を開始しても排他され、通知順と更新順が一致する
        var update1 = service.UpdateState<TestWorkflowState>(key, async s =>
        {
            firstEntered.TrySetResult();
            await releaseFirst.Task;
            s.AppliedSequence.Add(1);
        });

        await firstEntered.Task;

        var update2 = service.UpdateState<TestWorkflowState>(key, s =>
        {
            s.AppliedSequence.Add(2);
            return Task.CompletedTask;
        });

        releaseFirst.SetResult();
        await Task.WhenAll(update1, update2);

        var latest = service.Get<TestWorkflowState>(id)!;
        Assert.Equal([1, 2], latest.AppliedSequence);
        Assert.Equal([1, 2], uiState.AppliedSequence);
        Assert.Equal([1, 2], uiAppliedOrder);
    }
}
