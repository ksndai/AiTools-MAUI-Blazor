namespace AiTools.Core.Services;

/// <summary>
/// Google Cloud TTS API 向けのテキスト整形・チャンク分割ロジック
/// </summary>
public static partial class GoogleCloudTtsTextChunker
{
    // API 上限 5,000 バイトに対して安全余裕を持たせた値
    public const int MaxApiBytes = 4500;

    private const string ParagraphSeparator = "\n\n";
    private const int ParagraphSeparatorBytes = 2;

    /// <summary>
    /// テキストを改行正規化し、API バイト上限内に収まるプレーンテキストチャンクへ分割
    /// </summary>
    public static List<string> SplitIntoChunks(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var normalizedText = text.Trim().ReplaceLineEndings("\n");
        var paragraphs = ParagraphSplitRegex().Split(normalizedText);

        var chunks = new List<string>();
        var sb = new StringBuilder();
        int currentBytes = 0;

        foreach (var rawParagraph in paragraphs)
        {
            var paragraph = rawParagraph.Trim();
            if (paragraph.Length == 0)
            {
                continue;
            }

            if (paragraph.Contains('\n'))
            {
                // 段落分割後の残存改行はすべて単独改行のため 1 パスで処理
                paragraph = SingleNewlineInParagraphRegex().Replace(
                    paragraph,
                    static m => m.Groups["punct"].Success ? m.Groups["punct"].Value : "。");
            }

            bool needsParagraphSeparator = sb.Length > 0;

            foreach (var rawSentence in SentenceSplitRegex().Split(paragraph))
            {
                var sentence = rawSentence.Trim();
                if (sentence.Length == 0)
                {
                    continue;
                }

                int sentenceBytes = Encoding.UTF8.GetByteCount(sentence);
                if (sentenceBytes > MaxApiBytes)
                {
                    throw new InvalidOperationException("1文が長すぎてAPI制限を超えています。適度に句読点を入れてください。");
                }

                int separatorBytes = needsParagraphSeparator ? ParagraphSeparatorBytes : 0;
                if (currentBytes + separatorBytes + sentenceBytes > MaxApiBytes)
                {
                    chunks.Add(sb.ToString());
                    sb.Clear();
                    currentBytes = 0;
                    needsParagraphSeparator = false;
                }

                if (needsParagraphSeparator)
                {
                    sb.Append(ParagraphSeparator);
                    currentBytes += ParagraphSeparatorBytes;
                    needsParagraphSeparator = false;
                }

                sb.Append(sentence);
                currentBytes += sentenceBytes;
            }
        }

        if (sb.Length > 0)
        {
            chunks.Add(sb.ToString());
        }

        return chunks;
    }

    // 空白のみの行も段落区切りとして扱うためのパターン
    [GeneratedRegex(@"\n(?:[ \t　]*\n)+")]
    private static partial Regex ParagraphSplitRegex();

    // 句点なしの単独改行による 1 文長エラー防止（直前が句点＋閉じ括弧なら改行除去のみ）
    [GeneratedRegex(@"(?<punct>[。！？!?][」』）】]*)?[ \t　]*\n[ \t　]*")]
    private static partial Regex SingleNewlineInParagraphRegex();

    // 連続する「！？」や閉じ括弧の途中での文分断を防止
    [GeneratedRegex(@"(?<=[。！？!?][」』）】]*)(?![。！？!?」』）】])")]
    private static partial Regex SentenceSplitRegex();
}
