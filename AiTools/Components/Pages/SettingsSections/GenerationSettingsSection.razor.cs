namespace AiTools.Components.Pages.SettingsSections;

/// <summary>
/// コンテンツ生成に関する設定セクションの制御
/// </summary>
public partial class GenerationSettingsSection
{
    /// <summary>
    /// アプリケーション設定データ
    /// </summary>
    [Parameter, EditorRequired]
    public AppSettings Settings { get; set; } = default!;
}