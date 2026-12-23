namespace AiTools.Components.Shared;

/// <summary>
/// メインレイアウト用アイコンボタンコンポーネント
/// </summary>
public partial class AppNavBarButton
{
    /// <summary>
    /// 表示するアイコン
    /// </summary>
    [Parameter] public string? Icon { get; set; }

    /// <summary>
    /// ボタンの活性状態
    /// </summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>
    /// イベント通知用コールバック
    /// </summary>
    [Parameter] public EventCallback<MouseEventArgs> OnClick { get; set; }
}