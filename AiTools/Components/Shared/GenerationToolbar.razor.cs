namespace AiTools.Components.Shared;

/// <summary>
/// 生成ページの主要アクションツールバー
/// </summary>
public partial class GenerationToolbar
{
    /// <summary>
    /// 対象の生成状態
    /// </summary>
    [Parameter, EditorRequired] public IGenerationState State { get; set; } = default!;

    /// <summary>
    /// 新規ページ作成時のコールバック
    /// </summary>
    [Parameter] public EventCallback OnCreateNewPage { get; set; }

    /// <summary>
    /// 削除実行時のコールバック
    /// </summary>
    [Parameter] public EventCallback OnDelete { get; set; }

    /// <summary>
    /// 追加のアクションボタングループ
    /// </summary>
    [Parameter] public RenderFragment? ActionButtons { get; set; }

    /// <summary>
    /// 実効処理中フラグ
    /// </summary>
    private bool IsProcessing => Logic.HasActiveWorkflow(State.HistoryId);

    /// <summary>
    /// コンテンツ取得ワークフローが実行中かどうか
    /// </summary>
    private bool IsFetchingContent =>
        Deps.WorkflowManagerService.IsWorkflowRunning(new WorkflowKey(State.HistoryId, TaskType.GetContent, State.Page));

    /// <summary>
    /// 生成結果の存在判定
    /// </summary>
    private bool HasResult => State.HasResult();

    /// <summary>
    /// コンテンツ取得またはキャンセルの実行
    /// </summary>
    private async Task HandleContentButtonClickAsync()
    {
        if (IsFetchingContent)
        {
            Deps.WorkflowManagerService.CancelWorkflow(new WorkflowKey(State.HistoryId, TaskType.GetContent, State.Page));
            return;
        }

        await RefreshContentAsync();
    }

    /// <summary>
    /// コンテンツの再取得
    /// </summary>
    public async Task RefreshContentAsync()
    {
        if (!Logic.ValidateForExecution(State, TaskType.GetContent))
        {
            return;
        }

        if (State.HasResult() && !await Deps.DialogService.ShowConfirmAsync(
            "最新情報の取得",
            "コンテンツ情報を再取得しますか？",
            submitText: "取得",
            detailText: "既存の生成物との整合性が失われる場合があります。"))
        {
            return;
        }

        Deps.StartWorkflowService.Start(TaskType.GetContent, State);

        Deps.NavigationService.NavigateTo(State.Page, new(State.HistoryId, ReplaceHistory: true));
    }
}