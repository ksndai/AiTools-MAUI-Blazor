namespace AiTools.Services.Workflow.Manager;

/// <summary>
/// 戻り値を持つワークフローの基本定義インターフェース
/// </summary>
public interface IWorkflow
{
    Guid ExecutionId { get; }
    WorkflowKey Key { get; }
    string? ProcessName { get; }
    bool IsSilent => false;
    Task ExecuteAsync(CancellationToken cancellationToken);
    IWorkflowStateService StateService { set; }
    IWorkflowManagerService WorkflowManager { set; }
    object? GetInitialState();
    event Func<WorkflowProgressMsgEventArgs, Task>? OnProgressMsg;
}

/// <summary>
/// ワークフロー実装の共通処理（ID生成、通知メソッドなど）を提供する基底クラス
/// </summary>
public abstract class TypedWorkflowBase<TState>(IWorkflowArgs args)
    : IWorkflow
    where TState : class
{
    public IWorkflowArgs BaseArgs { get; } = args;
    public IWorkflowStateService StateService { get; set; } = default!;
    public IWorkflowManagerService WorkflowManager { get; set; } = default!;

    public Guid ExecutionId { get; } = Guid.NewGuid();
    public abstract string? ProcessName { get; }
    public virtual bool IsSilent => false;

    public abstract Task ExecuteAsync(CancellationToken cancellationToken);

    public event Func<WorkflowProgressMsgEventArgs, Task>? OnProgressMsg;

    public object? GetInitialState() => BaseArgs.GetInitialState();
    public WorkflowKey Key => BaseArgs.Key;

    protected TState GetLatestState()
        => StateService.Get<TState>(Key.Id) ?? (TState)BaseArgs.GetInitialState()!;

    /// <summary>
    /// 子ワークフローを同期的に実行します。
    /// </summary>
    public async Task ExecuteChildWorkflowAsync<TChildWorkflow>(IWorkflowArgs childArgs, bool isSilent = false)
        where TChildWorkflow : class, IWorkflow
    {
        await WorkflowManager.ExecuteWorkflowAsync<TChildWorkflow>(childArgs, ExecutionId, isSilent);
    }

    /// <summary>
    /// State を更新するためのユーティリティメソッド。
    /// </summary>
    public async Task UpdateState(Func<TState, Task> action, bool saveImmediately = false)
    {
        await StateService.UpdateState(Key, action, saveImmediately);
    }

    /// <summary>
    /// ユーザー向けの進捗メッセージを通知します
    /// </summary>
    public async Task ReportProgress(string message)
        => await OnProgressMsg.InvokeEventSafelyAsync(new(ExecutionId, message));
}