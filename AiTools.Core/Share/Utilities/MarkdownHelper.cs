namespace AiTools.Core.Share.Utilities;

/// <summary>
/// Markdown形式のテキスト整形および変換処理の提供
/// </summary>
public static partial class MarkdownHelper
{
    /// <summary>
    /// Markdown解析用のパイプライン設定
    /// </summary>
    public static readonly MarkdownPipeline MarkdownPipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .UseSoftlineBreakAsHardlineBreak()
        .Build();

    /// <summary>
    /// Markdownテキストに対する標準的な整形処理の一括実行
    /// </summary>
    public static string NormalizeAndFormat(string markdownText)
    {
        return NormalizeBoldSpacing(markdownText);
    }

    /// <summary>
    /// 太字構文の周辺における空白の制御とレンダリング不備の補正
    /// </summary>
    public static string NormalizeBoldSpacing(string markdownText)
    {
        if (string.IsNullOrEmpty(markdownText))
        {
            return markdownText;
        }

        string spacedText = BoldTextRegex().Replace(markdownText, match =>
        {
            bool isStartOfLine = match.Index == 0 ||
                                 markdownText[match.Index - 1] == '\n' ||
                                 markdownText[match.Index - 1] == '\r';

            string content = match.Groups[1].Value;

            if (isStartOfLine)
            {
                return $"**{content}** ";
            }
            else
            {
                return $" **{content}** ";
            }
        });

        return MultipleSpacesRegex().Replace(spacedText, " ");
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
    /// 太字構文検知用の正規表現
    /// </summary>
    [GeneratedRegex(@"\*\*((?:(?!\*\*).)+?)\*\*")]
    private static partial Regex BoldTextRegex();

    /// <summary>
    /// 連続する空白文字検知用の正規表現
    /// </summary>
    [GeneratedRegex(@"(?<=\S)[ ]{2,}")]
    private static partial Regex MultipleSpacesRegex();
}
