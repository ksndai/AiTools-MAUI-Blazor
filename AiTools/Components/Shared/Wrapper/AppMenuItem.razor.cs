namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// アプリケーション内で使用するメニュー項目の定義
/// </summary>
public partial class AppMenuItem
{
    /// <summary>
    /// 表示名称
    /// </summary>
    [Parameter]
    public string? Label { get; set; } = null;

    /// <summary>
    /// 表示アイコン
    /// </summary>
    [Parameter]
    public string? Icon { get; set; } = null;

    /// <summary>
    /// アイコンの表示色
    /// </summary>
    [Parameter]
    public Color IconColor { get; set; } = Color.Primary;

    /// <summary>
    /// クリック時の実行処理
    /// </summary>
    [Parameter]
    public EventCallback OnClick { get; set; }

    /// <summary>
    /// 非活性状態の制御
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; } = false;
}