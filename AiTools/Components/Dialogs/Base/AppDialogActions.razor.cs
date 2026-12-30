namespace AiTools.Components.Dialogs.Base;

/// <summary>
/// ダイアログの下部アクションエリアを制御するコンポーネント
/// </summary>
public partial class AppDialogActions
{
    /// <summary>
    /// キャンセルボタンの表示テキスト
    /// </summary>
    [Parameter] public string CancelText { get; set; } = "キャンセル";

    /// <summary>
    /// 確定ボタンの表示テキスト
    /// </summary>
    [Parameter] public string SubmitText { get; set; } = "OK";

    /// <summary>
    /// キャンセルボタンの配色
    /// </summary>
    [Parameter] public Color CancelColor { get; set; } = Color.Primary;

    /// <summary>
    /// 確定ボタンの配色
    /// </summary>
    [Parameter] public Color SubmitColor { get; set; } = Color.Primary;

    /// <summary>
    /// キャンセルボタンの表示状態
    /// </summary>
    [Parameter] public bool ShowCancelButton { get; set; } = true;

    /// <summary>
    /// 確定ボタンの表示状態
    /// </summary>
    [Parameter] public bool ShowSubmitButton { get; set; } = true;

    /// <summary>
    /// 確定ボタンの非活性状態
    /// </summary>
    [Parameter] public bool SubmitDisabled { get; set; } = false;

    /// <summary>
    /// キャンセル操作時のコールバック
    /// </summary>
    [Parameter] public EventCallback OnCancel { get; set; }

    /// <summary>
    /// 確定操作時のコールバック
    /// </summary>
    [Parameter] public EventCallback OnSubmit { get; set; }

    /// <summary>
    /// カスタムコンテンツのレンダリング領域
    /// </summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}