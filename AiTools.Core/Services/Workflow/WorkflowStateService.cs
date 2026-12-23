namespace AiTools.Core.Services.Workflow;

/// <summary>
/// ワークフローの状態管理を担うインターフェース
/// </summary>
public interface IWorkflowStateService
{
    /// <summary>
    /// 状態変更時に発行される通知イベント
    /// </summary>
    event Func<IStateUpdateCommand, Task>? OnStateChanged;

    /// <summary>
    /// 状態変更通知の実行
    /// </summary>
    Task NotifyStateChanged(WorkflowKey key);

    /// <summary>
    /// 管理対象への新規状態の登録
    /// </summary>
    Task Register(WorkflowKey key, object state);

    /// <summary>
    /// 管理中の全状態から指定型に一致するリストの取得
    /// </summary>
    IEnumerable<T> GetAllStates<T>() where T : class;

    /// <summary>
    /// 指定IDに対応する状態のクローン取得
    /// </summary>
    T? Get<T>(Guid id) where T : class;

    /// <summary>
    /// 状態情報に含まれるタイトルの抽出
    /// </summary>
    string? GetTitle(Guid id);

    /// <summary>
    /// 排他制御を伴う状態の更新および通知処理
    /// </summary>
    Task UpdateState<T>(WorkflowKey key, Func<T, Task> updateAction, bool saveImmediately = false) where T : class;

    /// <summary>
    /// 管理対象からの状態の削除
    /// </summary>
    Task Remove(WorkflowKey key);
}

/// <summary>
/// 状態更新処理のカプセル化と型安全な適用を行うインターフェース
/// </summary>
public interface IStateUpdateCommand
{
    /// <summary>
    /// ワークフロー識別キーの取得
    /// </summary>
    WorkflowKey Key { get; }

    /// <summary>
    /// 指定された対象への更新処理の適用試行
    /// </summary>
    Task<bool> TryApply<T>(T target) where T : class;
}

/// <summary>
/// ワークフロー状態のメモリ管理、排他制御、および通知の統合管理クラス
/// </summary>
public class WorkflowStateService(IServiceProvider serviceProvider, ILogger<WorkflowStateService> logger) : IWorkflowStateService
{
    /// <summary>
    /// メモリ上の状態保持用ディクショナリ
    /// </summary>
    private readonly ConcurrentDictionary<Guid, object> _states = new();

    /// <summary>
    /// ワークフロー単位の細粒度排他制御マネージャ
    /// </summary>
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _semaphores = new();

    /// <summary>
    /// 現在保持中のセマフォ数（単体テストでのリーク検証用）
    /// </summary>
    internal int ActiveSemaphoreCount => _semaphores.Count;

    /// <summary>
    /// 状態変更通知用の非同期イベント
    /// </summary>
    public event Func<IStateUpdateCommand, Task>? OnStateChanged;

    /// <summary>
    /// 状態の登録処理
    /// </summary>
    public async Task Register(WorkflowKey key, object state)
    {
        var semaphore = _semaphores.GetOrAdd(key.Id, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync();
        bool shouldRemoveSemaphore = false;
        try
        {
            if (!_states.ContainsKey(key.Id))
            {
                // 初回永続化が成功してから辞書へ公開し、未確定状態の観測・競合を防ぐ
                await SaveInternal(state);
                _states[key.Id] = state;
            }
        }
        catch (Exception ex)
        {
            shouldRemoveSemaphore = !_states.ContainsKey(key.Id);
            logger.LogError(ex, "State登録時の永続化に失敗しました。ID: {Id}", key.Id);
            throw;
        }
        finally
        {
            if (shouldRemoveSemaphore)
            {
                _semaphores.TryRemove(new KeyValuePair<Guid, SemaphoreSlim>(key.Id, semaphore));
            }
            semaphore.Release();
        }

        await NotifyStateChanged(key);
    }

    /// <summary>
    /// 指定IDに関連するリソースの破棄処理
    /// </summary>
    public async Task Remove(WorkflowKey key)
    {
        if (_states.TryRemove(key.Id, out _))
        {
            _semaphores.TryRemove(key.Id, out _);
            await NotifyStateChanged(key);
            logger.LogDebug("Stateとセマフォを辞書から解放しました。ID: {Id}", key.Id);
        }
    }

    /// <summary>
    /// 指定型に基づく全状態の列挙取得
    /// </summary>
    public IEnumerable<T> GetAllStates<T>() where T : class
    {
        return _states.Values.OfType<T>();
    }

    /// <summary>
    /// 指定IDの状態のディープクローン取得
    /// </summary>
    public T? Get<T>(Guid id) where T : class
    {
        if (_states.TryGetValue(id, out var state) && state is T typedState)
        {
            return typedState.DeepClone();
        }
        return null;
    }

    /// <summary>
    /// 状態オブジェクトからのタイトル文字列の抽出
    /// </summary>
    public string? GetTitle(Guid id)
    {
        if (_states.TryGetValue(id, out var stateObj) && stateObj is ITitledState titled)
        {
            return titled.Title;
        }

        return null;
    }

    /// <summary>
    /// 排他制御下での状態更新、変更通知、および永続化の実行
    /// </summary>
    public async Task UpdateState<T>(WorkflowKey key, Func<T, Task> updateAction, bool saveImmediately = false) where T : class
    {
        if (!_states.ContainsKey(key.Id))
        {
            return;
        }

        var semaphore = _semaphores.GetOrAdd(key.Id, _ => new SemaphoreSlim(1, 1));

        try
        {
            await semaphore.WaitAsync();
            try
            {
                if (_states.TryGetValue(key.Id, out var stateObj) && stateObj is T state)
                {
                    async Task combinedAction(T target)
                    {
                        if (target is IAudioCacheHolder audioState)
                        {
                            if (TaskTypeLink.TryGetAudioTaskType(key.TaskType, out var linkedAudioType))
                            {
                                audioState.AudioCacheIds.Remove(linkedAudioType);
                                logger.LogDebug("音声 {AudioTask} を自動無効化しました。", linkedAudioType);
                            }
                        }

                        await updateAction(target);
                    }

                    await combinedAction(state);

                    if (saveImmediately)
                    {
                        await SaveInternal(state);
                    }

                    // 状態更新順と通知適用順の逆転を防ぐためロック内で通知を直列化
                    var command = new StateUpdateCommand<T>(key, combinedAction);
                    await OnStateChanged.InvokeEventSafelyAsync(command);
                }
            }
            finally
            {
                semaphore.Release();
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "State更新失敗。ID: {Id}", key.Id);
            throw;
        }
    }

    /// <summary>
    /// 状態に応じた保存処理の内部実行
    /// </summary>
    private async Task SaveInternal<T>(T state)
    {
        using var scope = serviceProvider.CreateScope();
        var sp = scope.ServiceProvider;

        if (state is IPersistableState persistableState)
        {
            await persistableState.SaveAsync(sp);
        }

        logger.LogDebug("状態を永続化しました。");
    }

    /// <summary>
    /// 状態変更通知の実行
    /// </summary>
    public async Task NotifyStateChanged(WorkflowKey key)
    {
        await OnStateChanged.InvokeEventSafelyAsync(new IdentityStateUpdateCommand(key));
    }

    private class StateUpdateCommand<TState>(WorkflowKey key, Func<TState, Task> action) : IStateUpdateCommand
        where TState : class
    {
        public WorkflowKey Key => key;

        public async Task<bool> TryApply<T>(T target) where T : class
        {
            if (target is TState typedTarget)
            {
                await action(typedTarget);
                return true;
            }

            return false;
        }
    }

    private class IdentityStateUpdateCommand(WorkflowKey key) : IStateUpdateCommand
    {
        public WorkflowKey Key => key;

        public Task<bool> TryApply<T>(T target) where T : class => Task.FromResult(true);
    }
}
