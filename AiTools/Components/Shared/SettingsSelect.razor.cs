namespace AiTools.Components.Shared;

public partial class SettingsSelect<TValue>
{
    [Parameter, EditorRequired] public TValue Value { get; set; }
    [Parameter] public EventCallback<TValue> ValueChanged { get; set; }
    [Parameter] public string Label { get; set; } = string.Empty;
    [Parameter] public bool Disabled { get; set; }

    [Parameter, EditorRequired]
    public IReadOnlyList<ISelectableOption<TValue>> Items { get; set; } = [];
}
