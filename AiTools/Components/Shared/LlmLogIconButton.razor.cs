namespace AiTools.Components.Shared;

/// <summary>
/// 実行ログが存在する場合にのみ表示されるAI実行ログ確認ボタン
/// </summary>
public partial class LlmLogIconButton
{
    /// <summary>
    /// 履歴ID
    /// </summary>
    [Parameter, EditorRequired] public Guid HistoryId { get; set; }

    /// <summary>
    /// タスク種別
    /// </summary>
    [Parameter] public TaskType? TaskType { get; set; }

    [Parameter] public bool Disabled { get; set; }
    [Parameter] public Size Size { get; set; } = Size.Medium;
    [Parameter] public Color Color { get; set; } = Color.Primary;
    [Parameter] public string? Style { get; set; }

    private bool _hasLogs = false;

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        LlmLoggingService.OnLogAdded += HandleLogAddedAsync;
    }

    protected override async Task OnParametersSetAsync()
    {
        await base.OnParametersSetAsync();
        await CheckLogsAsync();
    }

    /// <summary>
    /// ログ追加イベントのハンドラ
    /// </summary>
    private async Task HandleLogAddedAsync(LlmLogDto log)
    {
        if (log.HistoryId == HistoryId && (!TaskType.HasValue || log.TaskType == TaskType.Value))
        {
            await CheckLogsAsync();
        }
    }

    /// <summary>
    /// 指定履歴（およびタスク種別）の実行ログが存在するか確認
    /// </summary>
    private async Task CheckLogsAsync()
    {
        var exists = await LlmLogDbService.HasLogsAsync(HistoryId, TaskType);
        if (_hasLogs != exists)
        {
            _hasLogs = exists;
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// ログダイアログを開く
    /// </summary>
    private async Task OpenLogDialogAsync()
    {
        await Logic.OpenLlmExecutionLogDialogAsync(HistoryId, TaskType);
    }

    /// <summary>
    /// コンポーネント破棄時のイベントハンドラ解除
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        LlmLoggingService.OnLogAdded -= HandleLogAddedAsync;
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}