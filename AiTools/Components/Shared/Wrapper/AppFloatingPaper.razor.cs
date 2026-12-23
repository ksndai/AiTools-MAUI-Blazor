namespace AiTools.Components.Shared.Wrapper;

public partial class AppFloatingPaper
{
    [Parameter] public RenderFragment? ChildContent { get; set; } = null;
    [Parameter] public string? Class { get; set; } = null;
    [Parameter] public string? Style { get; set; } = null;
}
