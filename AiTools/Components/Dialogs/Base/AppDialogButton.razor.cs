namespace AiTools.Components.Dialogs.Base;

/// <summary>
/// ダイアログ内で使用する汎用ボタンコンポーネント
/// </summary>
public partial class AppDialogButton
{
    /// <summary>
    /// ボタンの表示テキスト
    /// </summary>
    [Parameter] public string Text { get; set; } = "";

    /// <summary>
    /// ボタンの配色設定
    /// </summary>
    [Parameter] public Color Color { get; set; } = Color.Primary;

    /// <summary>
    /// ボタンの非活性状態
    /// </summary>
    [Parameter] public bool Disabled { get; set; } = false;

    /// <summary>
    /// クリック時のコールバック
    /// </summary>
    [Parameter] public EventCallback OnClick { get; set; }

    /// <summary>
    /// ボタン前方に表示するアイコン
    /// </summary>
    [Parameter] public string? Icon { get; set; } = null;
}