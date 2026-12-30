namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// 共通アイコンボタンコンポーネント
/// </summary>
public partial class AppIconButton
{
    /// <summary>
    /// ボタンの表示色
    /// </summary>
    [Parameter] public Color Color { get; set; } = Color.Primary;

    /// <summary>
    /// ボタンのサイズ
    /// </summary>
    [Parameter] public Size Size { get; set; } = Size.Medium;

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

    /// <summary>
    /// スタイルの上書き指定
    /// </summary>
    [Parameter] public string Style { get; set; } = string.Empty;
}