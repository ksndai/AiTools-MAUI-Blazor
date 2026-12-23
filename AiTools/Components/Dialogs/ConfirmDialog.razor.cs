namespace AiTools.Components.Dialogs;

/// <summary>
/// ユーザーへの意思確認を行うシンプルな確認ダイアログ
/// </summary>
public partial class ConfirmDialog
{
    /// <summary>
    /// メインメッセージ
    /// </summary>
    [Parameter, EditorRequired] public string Message { get; set; }

    /// <summary>
    /// 詳細説明テキスト
    /// </summary>
    [Parameter] public string DetailText { get; set; } = "";

    /// <summary>
    /// 確定ボタンの表示名
    /// </summary>
    [Parameter, EditorRequired] public string SubmitText { get; set; }

    /// <summary>
    /// 確定ボタンの配色
    /// </summary>
    [Parameter, EditorRequired] public Color SubmitColor { get; set; }
}