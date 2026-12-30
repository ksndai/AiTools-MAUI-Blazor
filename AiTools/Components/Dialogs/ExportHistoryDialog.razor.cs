namespace AiTools.Components.Dialogs;

/// <summary>
/// 履歴データのバックアップ設定用ダイアログ
/// </summary>
public partial class ExportHistoryDialog
{
    /// <summary>
    /// ベースダイアログコンポーネントへの参照
    /// </summary>
    private AppDialogBase? _base;

    /// <summary>
    /// 音声データ含有フラグ
    /// </summary>
    private bool _includeAudio = true;

    /// <summary>
    /// 設定情報の確定とダイアログの終了
    /// </summary>
    void Submit()
    {
        _base?.Success(_includeAudio);
    }
}