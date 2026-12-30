namespace AiTools.Core.Share.Utilities;

/// <summary>
/// TTS（音声合成）向けテキストクレンジングユーティリティ
/// </summary>
public static partial class TtsTextCleaner
{
    /// <summary>
    /// 音声合成用テキストのクレンジング処理
    /// </summary>
    public static string CleanMarkdownForTts(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        // 音声適正化のための記号およびマークダウン置換処理
        var cleanText = TextCleaner.PrepareText(text);
        var protectedText = NumberedListRegex().Replace(cleanText, "$1、");
        var plainText = MarkdownHelper.ToPlainText(protectedText);
        var textWithColonPauses = ColonRegex().Replace(plainText, "、");
        var textWithDashPauses = DashRegex().Replace(textWithColonPauses, "、");
        var noEmojiText = EmojiRegex().Replace(textWithDashPauses, string.Empty);

        return noEmojiText.Trim();
    }

    /// <summary>
    /// 絵文字および制御文字検出用の正規表現定義
    /// </summary>
    [GeneratedRegex(
        @"\uFE0F|\u200D|" +
        @"[\u00a9\u00ae\u203C\u2049\u20E3\u2122\u2139\u2194-\u2199\u2300-\u23FF]|" +
        @"[\u3030\u303D\u3297\u3299]|" +
        @"[\u25A0-\u25FF\u2600-\u27FF\u2980-\u2BFF]|" +
        @"[\uD83C-\uD83E][\uDC00-\uDFFF]"
    )]
    private static partial Regex EmojiRegex();

    /// <summary>
    /// 番号付きリスト検出用の正規表現定義
    /// </summary>
    [GeneratedRegex(@"(^\s*[0-9]+)\.(?=\s)", RegexOptions.Multiline)]
    private static partial Regex NumberedListRegex();

    /// <summary>
    /// コロン検出用の正規表現定義
    /// </summary>
    [GeneratedRegex(@"(?<!https?|ftp)((?<!\d)(:|：)|(:|：)(?!\d))")]
    private static partial Regex ColonRegex();

    /// <summary>
    /// ダッシュ検出用の正規表現定義
    /// </summary>
    [GeneratedRegex(@"[―—]+")]
    private static partial Regex DashRegex();
}
