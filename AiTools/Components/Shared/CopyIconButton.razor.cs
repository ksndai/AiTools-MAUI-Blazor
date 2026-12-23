namespace AiTools.Components.Shared;

/// <summary>
/// クリップボードへのコピーアイコンボタン
/// </summary>
public partial class CopyIconButton
{
    /// <summary>
    /// コピー対象のテキスト
    /// </summary>
    [Parameter] public string? Text { get; set; }

    /// <summary>
    /// アイコンサイズ
    /// </summary>
    [Parameter] public Size Size { get; set; } = Size.Medium;

    /// <summary>
    /// アイコンカラー
    /// </summary>
    [Parameter] public Color Color { get; set; } = Color.Primary;

    /// <summary>
    /// 非活性状態
    /// </summary>
    [Parameter] public bool Disabled { get; set; } = false;

    /// <summary>
    /// 表示するアイコン
    /// </summary>
    [Parameter] public string Icon { get; set; } = Icons.Material.Filled.ContentCopy;

    /// <summary>
    /// 追加のスタイル
    /// </summary>
    [Parameter] public string? Style { get; set; }

    /// <summary>
    /// クリック時のコピー処理
    /// </summary>
    private async Task HandleClick()
    {
        if (!string.IsNullOrEmpty(Text))
        {
            await Logic.CopyToClipboardAsync(Text);
        }
    }
}