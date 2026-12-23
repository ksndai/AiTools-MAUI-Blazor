namespace AiTools.Components.Pages.SettingsSections;

public partial class SettingsHeader
{
    /// <summary>
    /// ヘッダーのタイトル
    /// </summary>
    [Parameter] public string Title { get; set; } = "";

    /// <summary>
    /// ヘッダーに表示するアイコン
    /// </summary>
    [Parameter] public string? Icon { get; set; } = null;
}
