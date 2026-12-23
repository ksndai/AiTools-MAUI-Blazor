namespace AiTools.Components.Dialogs;

/// <summary>
/// 機密情報の含有確認を行うダイアログ
/// </summary>
public partial class ConfirmSecretsDialog
{
    /// <summary>
    /// ベースダイアログコンポーネントへの参照
    /// </summary>
    private AppDialogBase? _base;

    /// <summary>
    /// 表示メッセージ
    /// </summary>
    [Parameter] public string Message { get; set; } = "";

    /// <summary>
    /// 機密情報の含定フラグ
    /// </summary>
    private bool _includeSecrets = false;

    /// <summary>
    /// 機密情報の含定状態を伴う確定処理
    /// </summary>
    void Submit()
    {
        // ダイアログの正常終了
        _base?.Success(_includeSecrets);
    }
}