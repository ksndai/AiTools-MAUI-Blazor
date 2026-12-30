namespace AiTools.Core.Services;

/// <summary>
/// タスク種別に応じて整形・解析されたAI出力結果
/// </summary>
public record ParsedTaskOutput(
    string NormalizedText,
    List<DialogueEntry>? PodcastDialogues = null);

public static class AiContentResponseParse
{
    /// <summary>
    /// タスク種別に応じてAI出力または外部取り込みテキストを整形・解析します。
    /// </summary>
    public static ParsedTaskOutput ParseTaskOutput(
        TaskType taskType,
        string rawText,
        DateTime? dateTime = null)
    {
        if (taskType == TaskType.Podcast)
        {
            var normalizedJson = TextCleaner.PrepareJson(rawText);
            var dialogues = ParsePodcastDialogue(normalizedJson, dateTime);
            return new ParsedTaskOutput(normalizedJson, dialogues);
        }

        return new ParsedTaskOutput(TextCleaner.PrepareText(rawText));
    }

    /// <summary>
    /// AIが生成したJSONを解析し、対話形式のリストに変換します。
    /// </summary>
    public static List<DialogueEntry> ParsePodcastDialogue(string rawJson, DateTime? dateTime = null)
    {
        var cleanedJson = TextCleaner.PrepareJson(rawJson);
        if (string.IsNullOrWhiteSpace(cleanedJson))
        {
            return [];
        }

        try
        {
            // ルートオブジェクトとしてデシリアライズ
            var root = JsonSerializer.Deserialize<JsonPodcastRoot>(cleanedJson, AppJsonSerializerOptions.Transfer);

            // データがない場合は空リスト
            if (root?.Dialogues is null)
            {
                return [];
            }

            var timestamp = dateTime ?? DateTime.Now;
            var result = new List<DialogueEntry>();

            foreach (var d in root.Dialogues)
            {
                if (string.IsNullOrWhiteSpace(d.Speaker) || string.IsNullOrWhiteSpace(d.Dialogue))
                {
                    continue;
                }

                var cleanedDialogue = TextCleaner.PrepareText(d.Dialogue);
                if (string.IsNullOrWhiteSpace(cleanedDialogue))
                {
                    continue;
                }

                if (!Enum.TryParse<Speaker>(d.Speaker, true, out var speaker))
                {
                    throw new FormatException($"不明な話者です: {d.Speaker}");
                }

                result.Add(new DialogueEntry(speaker, cleanedDialogue, result.Count, timestamp));
            }

            return result;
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
        var dialogues = ParsePodcastDialogue(json);
        return DisplayTextHelper.GetCopyPodcastText(dialogues);
    }
}
