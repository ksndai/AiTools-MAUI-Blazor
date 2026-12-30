namespace AiTools.Core.Share.Utilities;

/// <summary>
/// Markdown形式のテキスト整形および変換処理の提供
/// </summary>
public static class MarkdownHelper
{
    /// <summary>
    /// Markdown解析用のパイプライン設定
    /// </summary>
    public static readonly MarkdownPipeline MarkdownPipeline = new MarkdownPipelineBuilder()
        .UsePipeTables()
        .UseAutoLinks()
        .UseEmphasisExtras(EmphasisExtraOptions.Strikethrough)
        .UseCjkFriendlyEmphasis()
        .UseSoftlineBreakAsHardlineBreak()
        .DisableHtml()
        .Build();

    /// <summary>
    /// テキスト全体が単一のコードブロックで囲まれている場合に外側のフェンスを除去
    /// </summary>
    public static string RemoveOuterCodeBlock(string markdownText)
    {
        if (string.IsNullOrWhiteSpace(markdownText))
        {
            return markdownText;
        }

        var document = Markdown.Parse(markdownText.Trim());
        if (document is [FencedCodeBlock { ClosingFencedCharCount: > 0 } fencedCodeBlock])
        {
            return fencedCodeBlock.Lines.ToString();
        }

        return markdownText;
    }

    /// <summary>
    /// Markdown形式からプレーンテキストへの変換
    /// </summary>
    public static string ToPlainText(string markdownText)
    {
        if (string.IsNullOrEmpty(markdownText))
        {
            return markdownText;
        }

        return Markdown.ToPlainText(markdownText, MarkdownPipeline);
    }

    /// <summary>
    /// Markdown除去と改行除去を行い、指定文字数で省略した表示用テキストを生成
    /// </summary>
    public static string ToShortPlainText(string text, int displayLength = UiConstants.DisplayShortTextLength)
    {
        var plainText = ToPlainText(text);
        plainText = plainText.Replace("\r\n", "").Replace("\r", "").Replace("\n", "");

        return plainText.Length > displayLength
            ? $"{new string(plainText.AsSpan(0, displayLength))}..."
            : plainText;
    }
}
