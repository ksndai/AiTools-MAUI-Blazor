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

    private async Task HandleDeleteAsync()
    {
        if (Logic.WarnIfActiveWorkflow(HistoryId))
        {
            return;
        }

        var shortDisplayName = DisplayTextHelper.GetDisplayShortText(
            !string.IsNullOrWhiteSpace(Title) ? Title : HistoryConstants.UntitledHistory);
        if (!await DialogService.ShowConfirmAsync(
            "削除の確認",
            $"「{shortDisplayName}」を削除しますか？",
            submitText: "削除",
            submitColor: Color.Error,
            detailText: "関連するデータや音声も削除されます。\nこの操作は元に戻せません。"))
        {
            return;
        }

        try
        {
            // ワークフロー停止・再生停止・DBおよび紐づく物理ファイルの削除
            await HistoryManager.DeleteHistoryAsync(HistoryId);

            Snackbar.Add("履歴を削除しました。", Severity.Success);
            if (OnDeleted.HasDelegate)
            {
                await OnDeleted.InvokeAsync();
            }
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, "履歴の削除に失敗しました。");
        }
    }
}