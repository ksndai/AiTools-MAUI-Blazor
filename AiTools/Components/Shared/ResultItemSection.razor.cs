namespace AiTools.Components.Shared;

/// <summary>
/// 結果項目のセクション表示およびタスク実行するコンポーネント
/// </summary>
public partial class ResultItemSection
{
    /// <summary>
    /// 状態の管理オブジェクト
    /// </summary>
    [Parameter, EditorRequired] public IGenerationState State { get; set; } = default!;

    /// <summary>
    /// 実行するタスクの種類
    /// </summary>
    [Parameter, EditorRequired] public TaskType TaskType { get; set; }

    /// <summary>
    /// 表示用のテキストコンテンツ
    /// </summary>
    [Parameter] public string? Content { get; set; }

    /// <summary>
    /// 子要素の描画コンテンツ
    /// </summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// 表示用タイトルの解決
    /// </summary>
    private string EffectiveTitle => TaskTypeDisplayHelper.GetDisplayInfo(TaskType).DisplayName;

    /// <summary>
    /// 表示用アイコンの取得
    /// </summary>
    private string Icon => TaskTypeDisplayHelper.GetDisplayInfo(TaskType).Icon;

    /// <summary>
    /// コンテンツの保持フラグ
    /// </summary>
    private bool HasContent => State.HasContent(TaskType);

    /// <summary>
    /// 対応する音声タスクが実行中かどうか
    /// </summary>
    private bool IsAudioGenerating =>
        TaskTypeLink.TryGetAudioTaskType(TaskType, out var audioTaskType) &&
        Deps.WorkflowManagerService.IsWorkflowRunning(new WorkflowKey(State.HistoryId, audioTaskType, State.Page));

    /// <summary>
    /// タスクの実行中状態
    /// </summary>
    private bool IsProcessing =>
        !IsAudioGenerating &&
        Deps.WorkflowManagerService.IsWorkflowRunning(new WorkflowKey(State.HistoryId, TaskType, State.Page));

    /// <summary>
    /// タスクのキャンセル処理
    /// </summary>
    private void Cancel() =>
        Deps.WorkflowManagerService.CancelWorkflow(new WorkflowKey(State.HistoryId, TaskType, State.Page));

    /// <summary>
    /// タスクの生成処理
    /// </summary>
    private void Generate()
    {
        // 検証
        if (!Logic.ValidateForExecution(State, TaskType))
        {
            return;
        }

        Deps.StartWorkflowService.Start(TaskType, State);
    }

    /// <summary>
    /// 音声合成用のパラメータの取得
    /// </summary>
    private AudioArgs? TtsArgs => State.GetAudioArgs(TaskType);

    /// <summary>
    /// キャッシュされた音声識別子の取得
    /// </summary>
    private Guid? AudioId => State.GetAudioId(TaskType);

    /// <summary>
    /// 音声コントロールを表示可能か
    /// </summary>
    private bool ShowAudio => TtsArgs is not null || AudioId is not null;

    /// <summary>
    /// コピー対象テキストの解決
    /// </summary>
    private string? EffectiveCopyText => TaskType switch
    {
        TaskType.Podcast => DisplayTextHelper.GetCopyPodcastText(State.PodcastDialogues),
        _ => Content
    };
}