namespace AiTools.Services;

public static class AiContentResponseParse
{
    /// <summary>
    /// AIが生成したJSONを解析し、対話形式のリストに変換します。
    /// </summary>
    public static List<DialogueEntry> ParsePodcastDialogue(string rawJson, DateTime? dateTime = null)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return [];
        }

        try
        {
            // ルートオブジェクトとしてデシリアライズ
            var root = JsonSerializer.Deserialize<JsonPodcastRoot>(rawJson, AppJsonSerializerOptions.Transfer);

            // データがない場合は空リスト
            if (root?.Dialogues is null)
            {
                return [];
            }

            return [.. root.Dialogues
                .Where(d => !string.IsNullOrWhiteSpace(d.Dialogue) && !string.IsNullOrWhiteSpace(d.Speaker))
                .Select((d, index) =>
                {
                    if (!Enum.TryParse<Speaker>(d.Speaker, true, out var speaker))
                    {
                        throw new FormatException($"不明な話者です: {d.Speaker}");
                    }
                    return new DialogueEntry(speaker, d.Dialogue ?? string.Empty, index, dateTime ?? DateTime.Now);
                })];
        }
        catch (Exception ex)
        {
            throw new FormatException("ポッドキャスト対話の解析に失敗しました。", ex);
        }
    }

    /// <summary>
    /// ポッドキャストJSONを対話テキスト形式に変換します。
    /// </summary>
    public static string ConvertPodcastJsonToText(string json)
    {
        var prepared = TextCleaner.PrepareText(json);
        var dialogues = ParsePodcastDialogue(prepared);
        return DisplayTextHelper.GetCopyPodcastText(dialogues);
    }
}