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
    /// JSON出力に対する前処理（外側コードブロックの除去と前後空白のトリムのみ）
    /// </summary>
    public static string PrepareJson(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        return MarkdownHelper.RemoveOuterCodeBlock(text).Trim();
    }

    /// <summary>
    /// テキスト整形および正規化の一括処理
    /// </summary>
    public static string PrepareText(string text)
    {
        text = MarkdownHelper.RemoveOuterCodeBlock(text);
        text = RemoveTimestamps(text);
        var cleanText = RemoveCitations(text);

        return NormalizeTextWidth(cleanText).Trim();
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
    /// 字幕・文字起こし向けの正規化処理（日本語を含む行のみ文字幅を統一し、段落の空行は最大1行まで保持）
    /// </summary>
    public static string NormalizeTranscript(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        text = text.Replace("\r\n", "\n").Replace("\r", "\n");

        var lines = text.Split('\n');
        var sb = new StringBuilder(text.Length);

        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (trimmed.Length > 0 && ContainsJapanese(trimmed))
            {
                trimmed = NormalizeTextWidth(trimmed);
            }

            sb.Append(trimmed).Append('\n');
        }

        return ExcessiveNewlinesRegex().Replace(sb.ToString(), "\n\n").Trim();
    }

    /// <summary>
    /// 文字列内に日本語（ひらがな・カタカナ・漢字）が含まれるか判定
    /// </summary>
    private static bool ContainsJapanese(string text)
    {
        foreach (char c in text)
        {
            if (c is (>= '\u3040' and <= '\u309F')
                or (>= '\u30A0' and <= '\u30FF')
                or (>= '\u4E00' and <= '\u9FFF'))
            {
                return true;
            }
        }

        return false;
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
    /// テキスト幅の正規化処理（URL区間はそのまま保持）
    /// </summary>
    public static string NormalizeTextWidth(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var span = text.AsSpan();
        var sb = new StringBuilder(text.Length);
        int lastIndex = 0;

        foreach (var match in UrlExtractionRegex().EnumerateMatches(span))
        {
            AppendNormalizedSegment(sb, span[lastIndex..match.Index]);
            sb.Append(span.Slice(match.Index, match.Length));
            lastIndex = match.Index + match.Length;
        }

        AppendNormalizedSegment(sb, span[lastIndex..]);
        return sb.ToString();
    }

    /// <summary>
    /// URL以外のテキスト区間に対して全角英数記号の半角化と感嘆符・疑問符の全角化を適用
    /// </summary>
    private static void AppendNormalizedSegment(StringBuilder sb, ReadOnlySpan<char> segment)
    {
        for (int i = 0; i < segment.Length; i++)
        {
            char c = segment[i];

            if (c == '?')
            {
                sb.Append('？');
            }
            else if (c == '!' && !(i + 1 < segment.Length && segment[i + 1] == '['))
            {
                sb.Append('！');
            }
            else if ((c >= '０' && c <= '９') ||
                     (c >= 'Ａ' && c <= 'Ｚ') ||
                     (c >= 'ａ' && c <= 'ｚ') ||
                     HalfWidthTargetSymbols.Contains(c))
            {
                sb.Append((char)(c - 0xFEE0));
            }
            else
            {
                sb.Append(c);
            }
        }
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

    private const string TimestampBodyPattern =
        @"[^\]\)】）]*?(?<!\d)(?:\d{1,2}:)?\d{1,2}:[0-5]\d(?:[.,]\d{1,3})?(?!\d)[^\]\)】）]*";

    [GeneratedRegex(@"(https?:\/\/(?:www\.)?[-a-zA-Z0-9@:%._\+~#=]{1,256}\.[a-zA-Z0-9()]{1,6}\b(?:[-a-zA-Z0-9()@:%_\+.~#?&//=]*))", RegexOptions.IgnoreCase)]
    public static partial Regex UrlExtractionRegex();

    [GeneratedRegex(@"https?://", RegexOptions.IgnoreCase)]
    private static partial Regex UrlRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex ExcessiveNewlinesRegex();

    [GeneratedRegex(@"(?m)^[ \t　]+")]
    private static partial Regex LeadingWhitespaceRegex();

    [GeneratedRegex(
        @"\[" + TimestampBodyPattern + @"\]"
        + @"|\(" + TimestampBodyPattern + @"\)"
        + @"|【" + TimestampBodyPattern + @"】"
        + @"|（" + TimestampBodyPattern + @"）")]
    private static partial Regex VideoTimestampRegex();

    [GeneratedRegex(@"\[\[[^\]]+\]\]|\[[^\[\]]+\]")]
    private static partial Regex CitationRegex();

    [GeneratedRegex(@"(?m)^[-=]{3,}$")]
    private static partial Regex DecorativeLineRegex();
}
