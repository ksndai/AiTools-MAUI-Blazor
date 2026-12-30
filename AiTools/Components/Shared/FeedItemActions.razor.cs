namespace AiTools.Components.Shared;

/// <summary>
/// フィードアイテムに対する操作アクションの提供
/// </summary>
public partial class FeedItemActions
{
    /// <summary>
    /// 一意識別子
    /// </summary>
    [Parameter] public Guid HistoryId { get; set; }

    /// <summary>
    /// 各種生成タスクが選択された時のコールバック
    /// </summary>
    [Parameter] public EventCallback<TaskType> OnGenerateTask { get; set; }

    /// <summary>
    /// ブラウザ起動時のコールバック
    /// </summary>
    [Parameter] public EventCallback OnOpenBrowser { get; set; }

    /// <summary>
    /// 結果有無
    /// </summary>
    [Parameter] public bool HasResult { get; set; }

    /// <summary>
    /// メニューに表示する生成タスクの一覧
    /// </summary>
    private readonly List<TaskType> _availableTasks =
    [
        TaskType.Summary,
        TaskType.CommentAnalysis,
        TaskType.Podcast
    ];

    /// <summary>
    /// メニューからタスクが選択された際のハンドラ
    /// </summary>
    private async Task HandleGenerate(TaskType taskType)
    {
        if (OnGenerateTask.HasDelegate)
        {
            await OnGenerateTask.InvokeAsync(taskType);
        }
    }
}