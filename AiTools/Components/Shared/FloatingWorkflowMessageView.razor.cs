namespace AiTools.Components.Shared;

/// <summary>
/// ワークフローの実行状態を表示するフローティングメッセージビュー
/// </summary>
public partial class FloatingWorkflowMessageView
{
    [Parameter] public bool IsMinimized { get; set; }

    /// <summary>
    /// 重なり順の制御値
    /// </summary>
    private static int ZIndex => LayoutConstants.FloatingWorkflowMessageZIndex;

    private IReadOnlyDictionary<WorkflowKey, WorkflowDisplayMessage> RunningWorkflows => WorkflowNotifier.DisplayMessages;

    /// <summary>
    /// 実行中の処理存在判定
    /// </summary>
    private bool IsProcessing => RunningWorkflows.Count != 0;

    /// <summary>
    /// コンポーネントの初期化
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        // 基本クラスの初期化
        await base.OnInitializedAsync();

        // 状態変更通知の購読設定
        WorkflowNotifier.OnProgressChanged += OnWorkflowMsgChanged;
    }

    /// <summary>
    /// 関連ページへの遷移
    /// </summary>
    private void NavigateToPage(WorkflowKey key)
    {
        // 識別情報に基づく画面遷移の実行
        Logic.NavigateTo(key.Page, new(key.Id));
    }

    /// <summary>
    /// 進捗更新時の再描画
    /// </summary>
    private async Task OnWorkflowMsgChanged()
    {
        // UIスレッドでの更新要求
        await InvokeAsync(StateHasChanged);
    }

    public void Dispose()
    {
        WorkflowNotifier.OnProgressChanged -= OnWorkflowMsgChanged;
        GC.SuppressFinalize(this);
    }
}