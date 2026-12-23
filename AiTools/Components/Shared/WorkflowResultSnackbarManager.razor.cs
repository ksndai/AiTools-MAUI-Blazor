namespace AiTools.Components.Shared;

/// <summary>
/// ワークフロー完了通知の表示制御を行うマネージャー
/// </summary>
public partial class WorkflowResultSnackbarManager
{
    /// <summary>
    /// 初期化時のイベント購読登録
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        // 完了通知イベントの購読
        WorkflowNotifier.OnResultNotified += HandleWorkflowCompleted;
    }

    /// <summary>
    /// リソース解放およびイベント購読解除
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        // イベント購読の解除
        WorkflowNotifier.OnResultNotified -= HandleWorkflowCompleted;

        await base.DisposeAsync();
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