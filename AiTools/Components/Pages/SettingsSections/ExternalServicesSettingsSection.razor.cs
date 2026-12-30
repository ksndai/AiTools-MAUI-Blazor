namespace AiTools.Components.Pages.SettingsSections;

/// <summary>
/// 外部サービス連携設定セクションの制御
/// </summary>
public partial class ExternalServicesSettingsSection
{
    /// <summary>
    /// アプリケーション設定データ
    /// </summary>
    [Parameter, EditorRequired]
    public AppSettings Settings { get; set; } = default!;
}