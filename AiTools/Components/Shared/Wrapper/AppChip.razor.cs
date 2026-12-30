namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// 情報表示用の共通チップコンポーネント
/// </summary>
public partial class AppChip
{
    [Parameter] public string? Text { get; set; }

    [Parameter] public string? Icon { get; set; }

    [Parameter] public Variant Variant { get; set; } = Variant.Filled;

    [Parameter] public Color Color { get; set; } = Color.Inherit;

    [Parameter] public bool Label { get; set; }

    [Parameter] public string? Class { get; set; }

    [Parameter] public EventCallback OnClick { get; set; }
}
