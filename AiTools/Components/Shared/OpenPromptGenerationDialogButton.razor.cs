namespace AiTools.Components.Shared;

public partial class OpenPromptGenerationDialogButton
{
    /// <summary>
    /// 履歴ID
    /// </summary>
    [Parameter] public Guid? HistoryId { get; set; }

    [Parameter] public Size Size { get; set; } = Size.Medium;

    [Parameter] public bool IsIcon { get; set; }
}
