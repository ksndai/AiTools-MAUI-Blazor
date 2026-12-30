namespace AiTools.Core.Share.Utilities;

/// <summary>
/// 文字起こし整形用の話者・テキストセグメント
/// </summary>
public readonly record struct TranscriptSegment(string? Speaker, string? Text);

/// <summary>
/// 話者ラベル付き文字起こしテキストの整形を行うユーティリティクラス
/// </summary>
public static partial class TranscriptFormatter
{
    /// <summary>
    /// セグメント一覧から話者ラベル付き文字起こしテキストを生成
    /// </summary>
    public static string Format(IEnumerable<TranscriptSegment>? segments)
    {
        var validSegments = segments?.Where(s => !string.IsNullOrEmpty(s.Text)).ToList();

        if (validSegments is null || validSegments.Count == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        string? currentSpeaker = null;

        foreach (var item in validSegments)
        {
            var speaker = FormatSpeaker(item.Speaker);
            if (speaker != currentSpeaker)
            {
                if (sb.Length > 0)
                {
                    sb.AppendLine();
                }
                sb.Append($"**[{speaker}]** ");
                currentSpeaker = speaker;
            }

            AppendWithSmartSpacing(sb, item.Text);
        }

        return TextCleaner.NormalizeTranscript(sb.ToString());
    }

    /// <summary>
    /// 文字列連結時のスペース自動調整処理
    /// </summary>
    private static void AppendWithSmartSpacing(StringBuilder sb, string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        if (sb.Length > 0)
        {
            char lastChar = sb[^1];
            char firstChar = text[0];
            if (!char.IsWhiteSpace(lastChar))
            {
                bool isPrevAscii = char.IsAsciiLetterOrDigit(lastChar) || lastChar is ',' or '.' or '!' or '?' or ';' or ':' or ')' or ']' or '}' or '"';
                bool isNextAscii = char.IsAsciiLetterOrDigit(firstChar) || firstChar is '(' or '[' or '{' or '"';
                if (isPrevAscii && isNextAscii)
                {
                    sb.Append(' ');
                }
            }
        }
        sb.Append(text);
    }

    /// <summary>
    /// 話者識別子のフォーマット処理
    /// </summary>
    private static string FormatSpeaker(string? rawSpeaker)
    {
        if (string.IsNullOrWhiteSpace(rawSpeaker))
        {
            return "話者未特定";
        }
        var match = SpeakerRegex().Match(rawSpeaker);
        return match.Success && int.TryParse(match.Value, out int index) ? $"話者{index + 1}" : rawSpeaker;
    }

    /// <summary>
    /// 話者インデックス抽出用の正規表現生成処理
    /// </summary>
    [GeneratedRegex(@"\d+")]
    private static partial Regex SpeakerRegex();
}
