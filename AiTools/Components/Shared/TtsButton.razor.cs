namespace AiTools.Components.Shared;

public partial class TtsButton
{
    #region Parameters
    /// <summary>
    /// 音声生成に必要なすべての情報を含むパラメーターオブジェクト。
    /// </summary>
    [Parameter, EditorRequired]
    public AudioArgs Args { get; set; } = default!;

    /// <summary>
    /// ボタンに適用するカスタムCSSスタイル。
    /// </summary>
    [Parameter] public string Style { get; set; } = "";

    /// <summary>
    /// ボタンに適用するカスタムCSSスタイル。
    /// </summary>
    [Parameter] public string Class { get; set; } = "";

    // --- UI表示オプション  ---
    [Parameter] public bool FullWidth { get; set; } = false;
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public Size Size { get; set; } = Size.Medium;
    #endregion

    #region Component State
    /// <summary>
    /// このボタンが担当するテキストの音声が、現在生成中かどうかを判定します。
    /// </summary>
    private bool IsGenerating => Args is not null && WorkflowManagerService.IsWorkflowRunning(new(Args.Id, Args.TaskType, Args.Page));
    #endregion

    #region UI Event Handlers
    private void HandlePlayButtonClick()
    {
        if (Args is null) return;

        if (IsGenerating)
        {
            WorkflowManagerService.CancelWorkflow(new(Args.Id, Args.TaskType, Args.Page));
            return;
        }

        if (Logic.WarnIfActiveWorkflow(Args.Id))
        {
            return;
        }

        StartWorkflowService.Start(Args.TaskType, Args.State);
    }
    #endregion

    #region UI Helpers
    private Color GetButtonColor()
    {
        return IsGenerating ? Color.Warning : Color.Primary;
    }
    #endregion
}