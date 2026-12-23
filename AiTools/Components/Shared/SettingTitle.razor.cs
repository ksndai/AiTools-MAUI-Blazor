namespace AiTools.Components.Shared;

public partial class SettingTitle
{
    [Parameter, EditorRequired] public string Title { get; set; } = "";
    [Parameter] public bool IsTop { get; set; } = false;
    [Parameter] public string DetailText { get; set; } = "";
}
