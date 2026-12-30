namespace AiTools.Components.Pages.SettingsSections;

/// <summary>
/// 設定画面の各セクションで共通利用する展開パネルコンポーネント
/// </summary>
public partial class SettingsPanel
{
    [Parameter, EditorRequired] public string Title { get; set; } = string.Empty;
    [Parameter, EditorRequired] public string Icon { get; set; } = string.Empty;
    [Parameter] public RenderFragment? ChildContent { get; set; }

    private bool _isExpanded;
}