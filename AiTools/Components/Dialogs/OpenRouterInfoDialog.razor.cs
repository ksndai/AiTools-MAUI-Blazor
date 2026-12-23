namespace AiTools.Components.Dialogs;

/// <summary>
/// OpenRouterの利用状況および料金情報の詳細表示用ダイアログ
/// </summary>
public partial class OpenRouterInfoDialog
{
    /// <summary>
    /// OpenRouterから取得したキー情報および統計データ
    /// </summary>
    [Parameter] public OpenRouterKeyData? Data { get; set; }

    /// <summary>
    /// 通貨形式へのフォーマット処理
    /// </summary>
    private static string FormatMoney(decimal value)
    {
        // 小数点以下4桁の固定精度での文字列変換
        return value.ToString("N4");
    }
}