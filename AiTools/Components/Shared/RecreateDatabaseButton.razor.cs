namespace AiTools.Components.Shared;

public partial class RecreateDatabaseButton
{
    [Parameter]
    public bool FullWidth { get; set; } = false;

    private WorkflowSubscription? _workflowSub;
    private bool _isProcessing = false;

    protected override void OnInitialized()
    {
        _workflowSub = new(WorkflowManagerService, onRunning: () => InvokeAsync(StateHasChanged));
    }

    public void Dispose()
    {
        _workflowSub?.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task RecreateDatabase()
    {
        if (!await DialogService.ShowConfirmAsync(
            "データベース再作成の確認",
            "データベースを削除して再作成しますか？",
            submitText: "初期化する",
            submitColor: Color.Error,
            detailText: "この操作は元に戻せません。\nすべてのデータが失われます。\n設定は保持されます。"))
        {
            return;
        }

        try
        {
            _isProcessing = true;
            await InvokeAsync(StateHasChanged);

            await AudioPlaybackService.StopAsync();
            await AppInitializationService.RecreateDatabaseAsync();

            Snackbar.Add("データベースを削除して再作成しました。", Severity.Success);
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, "データベースの再作成に失敗しました。");
        }
        finally
        {
            _isProcessing = false;
            await InvokeAsync(StateHasChanged);
        }
    }
}