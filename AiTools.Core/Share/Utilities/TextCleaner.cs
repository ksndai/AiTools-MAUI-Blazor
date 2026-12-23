namespace AiTools.Core.Share.Utilities;

/// <summary>
/// テキストのクリーニングおよび正規化を行うユーティリティクラス
/// </summary>
public static partial class TextCleaner
{
    /// <summary>
    /// 半角化対象全角記号ホワイトリスト
    /// </summary>
    private static readonly HashSet<char> HalfWidthTargetSymbols =
    [
        '％', '：', '；', '，', '．', '／', '－'
    ];

    /// <summary>
    /// コメント文字列に対する一連のクリーニング処理の実行
    /// </summary>
    public static string? ProcessComment(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (ContainsUrl(text))
        {
            return null;
        }

        text = WebUtility.HtmlDecode(text);
        text = MarkdownHelper.ToPlainText(text);
        text = RemoveTimestamps(text);
        text = Normalize(text);

        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    /// <summary>
    /// 文字列内に含まれるタイムスタンプ表記の除去
    /// </summary>
    public static string RemoveTimestamps(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        return VideoTimestampRegex().Replace(text, string.Empty);
    }

    /// <summary>
    /// 改行や連続した空白を単一の半角スペースに集約した1行文字列への変換
    /// </summary>
    public static string ToSingleLine(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        return WhitespaceRegex().Replace(text, " ").Trim();
    }

    /// <summary>
    /// テキスト内の出典や引用表記の除去
    /// </summary>
    public static string RemoveCitations(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        return CitationRegex().Replace(text, string.Empty);
    }

    /// <summary>
    /// テキスト整形および正規化の一括処理
    /// </summary>
    public static string PrepareText(string text)
    {
        text = RemoveTimestamps(text);
        var cleanText = RemoveCitations(text);
        var finalText = MarkdownHelper.NormalizeAndFormat(cleanText);

        return NormalizeTextWidth(finalText).Trim();
    }

    /// <summary>
    /// 表示や保存に適した形式へのテキスト正規化
    /// </summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        text = text.Replace("\r\n", "\n").Replace("\r", "\n");
        text = NormalizeTextWidth(text);
        text = DecorativeLineRegex().Replace(text, "\n\n---\n\n");
        text = LeadingWhitespaceRegex().Replace(text, string.Empty);
        text = ExcessiveNewlinesRegex().Replace(text, "\n\n");

        return text.Trim();
    }

    /// <summary>
    /// 文字列内におけるURLの有無の判定
    /// </summary>
    public static bool ContainsUrl(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        return UrlRegex().IsMatch(text);
    }

    /// <summary>
    /// テキスト幅の正規化処理
    /// </summary>
    public static string NormalizeTextWidth(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var urls = new List<string>();
        var tempText = UrlExtractionRegex().Replace(text, match =>
        {
            urls.Add(match.Value);
            return $"__URL_PLACEHOLDER_{urls.Count - 1}__";
        });

        var buffer = tempText.ToCharArray();
        for (int i = 0; i < buffer.Length; i++)
        {
            char c = buffer[i];
            if (c >= '！' && c <= '｝')
            {
                if ((c >= '０' && c <= '９') ||
                    (c >= 'Ａ' && c <= 'Ｚ') ||
                    (c >= 'ａ' && c <= 'ｚ') ||
                    HalfWidthTargetSymbols.Contains(c))
                {
                    buffer[i] = (char)(c - 0xFEE0);
                }
            }
        }
        tempText = new string(buffer);

        tempText = HalfWidthExclamationRegex().Replace(tempText, "！");
        tempText = tempText.Replace("?", "？");

        if (urls.Count > 0)
        {
            tempText = PlaceholderRegex().Replace(tempText, match =>
            {
                if (int.TryParse(match.Groups[1].Value, out int index) && index >= 0 && index < urls.Count)
                {
                    return urls[index];
                }
                return match.Value;
            });
        }

        return tempText;
    }

    /// <summary>
    /// 文字列から最初に見つかった有効なURLを抽出
    /// </summary>
    public static string? ExtractFirstUrl(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }
        var match = UrlExtractionRegex().Match(text);
        return match.Success ? match.Value : null;
    }

    [GeneratedRegex(@"(https?:\/\/(?:www\.)?[-a-zA-Z0-9@:%._\+~#=]{1,256}\.[a-zA-Z0-9()]{1,6}\b(?:[-a-zA-Z0-9()@:%_\+.~#?&//=]*))", RegexOptions.IgnoreCase)]
    public static partial Regex UrlExtractionRegex();

    [GeneratedRegex(@"!(?!\[)")]
    private static partial Regex HalfWidthExclamationRegex();

    [GeneratedRegex(@"https?://", RegexOptions.IgnoreCase)]
    private static partial Regex UrlRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex ExcessiveNewlinesRegex();

    [GeneratedRegex(@"(?m)^[ \t　]+")]
    private static partial Regex LeadingWhitespaceRegex();

    [GeneratedRegex(
        @"(?:(?<b1>\[)|(?<b2>\()|(?<b3>【)|(?<b4>（))"
        + @"(?<content>(?=[^\]\)】）]*?(?<time>(?<!\d)(?:\d{1,2}:)?\d{1,2}:[0-5]\d(?:[.,]\d{1,3})?)(?!\d))[^\]\)】）]*)"
        + @"(?(b1)\]|(?(b2)\)|(?(b3)】|）)))")]
    private static partial Regex VideoTimestampRegex();

    [GeneratedRegex(@"\[\[[^\]]+\]\]|\[[^\[\]]+\]")]
    private static partial Regex CitationRegex();

    [GeneratedRegex(@"(?m)^[-=]{3,}$")]
    private static partial Regex DecorativeLineRegex();

    [GeneratedRegex(@"__URL_PLACEHOLDER_(\d+)__")]
    private static partial Regex PlaceholderRegex();
}
