namespace AiTools.Components.Shared;

/// <summary>
/// ワークフロー完了通知の表示制御を行うマネージャー
/// </summary>
public partial class WorkflowResultSnackbarManager
{
    protected override void OnInitialized()
    {
        WorkflowNotifier.OnResultNotified += HandleWorkflowCompleted;
    }

    public void Dispose()
    {
        WorkflowNotifier.OnResultNotified -= HandleWorkflowCompleted;
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// ワークフロー完了通知の受信と表示制御
    /// </summary>
    private async Task HandleWorkflowCompleted(WorkflowResultEventArgs e)
    {
        await InvokeAsync(() =>
        {
            Task OnClickAction(Snackbar _)
            {
                AppNavigationService.NavigateTo(e.Key.Page, new(e.Key.Id));
                return Task.CompletedTask;
            }

            var severity = e.ResultType switch
            {
                WorkflowResultType.Error => Severity.Error,
                WorkflowResultType.Success => Severity.Success,
                WorkflowResultType.Warning => Severity.Warning,
                WorkflowResultType.Info => Severity.Info,
                _ => Severity.Normal
            };

            Snackbar.Add(e.Message, severity, config =>
            {
                config.OnClick = OnClickAction;
                config.RequireInteraction = severity == Severity.Error;
            });
        });
    }
}