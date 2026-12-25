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
}
