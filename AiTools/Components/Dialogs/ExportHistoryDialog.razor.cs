namespace AiTools.Components.Dialogs;

/// <summary>
/// 履歴データのエクスポート設定用ダイアログ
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
    /// 最大出力件数
    /// </summary>
    private int _exportCount = 10;

    /// <summary>
    /// エクスポート設定のデータ構造
    /// </summary>
    public record ExportHistoryOptions(bool IncludeAudio, int MaxCount);

    /// <summary>
    /// 設定情報の確定とダイアログの終了
    /// </summary>
    void Submit()
    {
        // 選択されたオプションの集約
        var options = new ExportHistoryOptions(_includeAudio, _exportCount);

        // 呼び出し元への結果返却
        _base?.Success(options);
    }
}