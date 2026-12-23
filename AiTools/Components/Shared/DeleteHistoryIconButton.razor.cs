namespace AiTools.Components.Shared;

/// <summary>
/// 履歴の削除確認ダイアログ表示と削除処理を行うアイコンボタン
/// </summary>
public partial class DeleteHistoryIconButton
{
    /// <summary>
    /// 削除対象のID
    /// </summary>
    [Parameter, EditorRequired] public Guid HistoryId { get; set; }

    /// <summary>
    /// 削除確認ダイアログに表示するタイトル
    /// </summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>
    /// 削除が正常に完了した際のコールバック
    /// </summary>
    [Parameter] public EventCallback OnDeleted { get; set; }

    [Parameter] public bool Disabled { get; set; }
    [Parameter] public Size Size { get; set; } = Size.Medium;
    [Parameter] public string? Style { get; set; }

    /// <summary>
    /// 処理実行中または外部からのDisabled指定がある場合は無効化
    /// </summary>
    private bool IsEffectiveDisabled => Disabled || Logic.HasActiveWorkflow(HistoryId);

    private async Task HandleDeleteAsync()
    {
        bool isDeleted = await Logic.ConfirmAndDeleteHistoryAsync(HistoryId, Title);
        if (isDeleted && OnDeleted.HasDelegate)
        {
            await OnDeleted.InvokeAsync();
        }
    }
}