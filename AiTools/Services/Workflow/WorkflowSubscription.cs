namespace AiTools.Services.Workflow;

public sealed class WorkflowSubscription : IDisposable
{
    private readonly IWorkflowManagerService _workflowManager;
    private readonly Func<Task>? _runningHandler;
    private readonly Func<Guid, Task>? _dataHandler;
    private bool _disposed;

    public WorkflowSubscription(
        IWorkflowManagerService workflowManager,
        Func<Task>? onRunning = null,
        Func<Guid, Task>? onData = null)
    {
        _workflowManager = workflowManager;

        if (onRunning is not null)
        {
            _runningHandler = () => _disposed ? Task.CompletedTask : onRunning();
            _workflowManager.OnRunningChanged += _runningHandler;
        }

        if (onData is not null)
        {
            _dataHandler = id => _disposed ? Task.CompletedTask : onData(id);
            _workflowManager.OnDataUpdated += _dataHandler;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_runningHandler is not null)
        {
            _workflowManager.OnRunningChanged -= _runningHandler;
        }

        if (_dataHandler is not null)
        {
            _workflowManager.OnDataUpdated -= _dataHandler;
        }
    }
}
