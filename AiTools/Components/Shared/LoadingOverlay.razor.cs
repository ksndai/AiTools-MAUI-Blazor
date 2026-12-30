namespace AiTools.Components.Shared;

public partial class LoadingOverlay
{
    [Parameter]
    public bool IsLoading { get; set; } = false;

    [Parameter]
    public bool Absolute { get; set; } = false;

    /// <summary>
    /// オーバーレイの重なり順
    /// </summary>
    [Parameter]
    public int? ZIndex { get; set; }
}
