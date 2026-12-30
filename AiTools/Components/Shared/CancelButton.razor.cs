namespace AiTools.Components.Shared;

public partial class CancelButton
{
    [Parameter] public EventCallback<MouseEventArgs> OnClick { get; set; }
    [Parameter] public bool FullWidth { get; set; } = false;
    [Parameter] public Size Size { get; set; } = Size.Medium;
}
