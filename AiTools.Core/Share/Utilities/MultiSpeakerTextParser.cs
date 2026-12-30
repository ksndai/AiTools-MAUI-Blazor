namespace AiTools.Core.Share.Utilities;

/// <summary>
/// 複数話者形式のテキストを話者ごとの発話リストへ解析するパーサー
/// </summary>
public static class MultiSpeakerTextParser
{
    /// <summary>
    /// 入力テキストから複数話者データへの解析
    /// </summary>
    public static List<TextItem> Parse(string input)
    {
        var result = new List<TextItem>();

        // 行単位の分割処理
        var lines = input.Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries);

        // 話者識別のための基準値定義
        string? firstSpeakerName = null;

        foreach (var line in lines)
        {
            // 区切り文字による名前と本文の分離
            var separatorIndex = line.IndexOfAny([':', '：']);
            if (separatorIndex == -1)
            {
                continue;
            }

            var rawName = line[..separatorIndex].Trim();
            var content = line[(separatorIndex + 1)..].Trim();

            if (string.IsNullOrWhiteSpace(rawName))
            {
                continue;
            }

            // 基準となる最初の話者名の設定
            firstSpeakerName ??= rawName;

            // 話者名の一致確認による話者区分の割り当て
            var speaker = (rawName == firstSpeakerName)
                          ? Speaker.Female
                          : Speaker.Male;

            result.Add(new TextItem(speaker, content));
        }

        return result;
    }
}
