namespace AiTools.Components.Shared;

/// <summary>
/// 外部AI連携ページへ遷移するアイコンボタン
/// </summary>
public partial class ExternalAiIconButton
{
    /// <summary>
    /// 対象とするID
    /// </summary>
    [Parameter, EditorRequired] public Guid HistoryId { get; set; }

    [Parameter] public bool Disabled { get; set; }
    [Parameter] public Size Size { get; set; } = Size.Medium;
    [Parameter] public bool HasResult { get; set; }
    [Parameter] public string? Style { get; set; }

    private Color EffectiveColor => HasResult ? Color.Primary : Color.Info;

    private void NavigateToExternalAiPage()
    {
        Logic.NavigateTo(AppPage.ExternalAi, new(HistoryId));
    }

    private FeatureInfo? GetFeatureInfo()
    {
        return Deps.FeatureService.GetFeatureInfo(AppPage.ExternalAi);
    }
}