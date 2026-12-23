namespace AiTools.Components.Dialogs;

/// <summary>
/// 権限取得や実行の最終確認を行うダイアログ
/// </summary>
public partial class PermissionConfirmDialog
{
    /// <summary>
    /// 確認メッセージの内容
    /// </summary>
    [Parameter] public string Message { get; set; } = "";

    /// <summary>
    /// 確定ボタンに表示するテキスト
    /// </summary>
    [Parameter] public string SubmitText { get; set; } = "OK";
}