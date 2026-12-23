namespace AiTools.Components.Pages.Base;

public partial class AppPageButton
{
    [Parameter] public string? Icon { get; set; } = null;
    [Parameter] public Color Color { get; set; } = Color.Error;
    [Parameter] public bool Disabled { get; set; } = false;
    [Parameter] public EventCallback OnClick { get; set; }
}
