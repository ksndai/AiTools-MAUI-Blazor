namespace AiTools.Components.Shared;

/// <summary>
/// テキスト情報の表示とシンタックスハイライトを行うフィールドコンポーネント
/// </summary>
public partial class TextDisplayField
{
    /// <summary>
    /// 表示対象のテキスト内容
    /// </summary>
    [Parameter] public string? Value { get; set; }

    /// <summary>
    /// ハイライト言語
    /// </summary>
    [Parameter] public string? Language { get; set; }

    /// <summary>
    /// 表示オプション
    /// </summary>
    [Parameter] public TextDisplayOptions DisplayOptions { get; set; } = TextDisplayOptions.Default;
}