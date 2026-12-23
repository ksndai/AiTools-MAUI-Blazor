namespace AiTools.Share.Utilities;

/// <summary>
/// ログ出力用JSONおよびテキストの整形・省略処理を提供するユーティリティクラス
/// </summary>
public static class JsonLogFormatter
{
    /// <summary>
    /// 文字列カットの閾値
    /// </summary>
    private const int MaxStringLength = 200;

    /// <summary>
    /// 配列要素数の上限値
    /// </summary>
    private const int MaxArrayElements = 3;

    /// <summary>
    /// 同一プロパティ構造が連続する要素の許容上限値
    /// </summary>
    private const int MaxConsecutiveSameStructure = 3;

    /// <summary>
    /// 複数のJSON文字列から、同一プロパティ構造が連続する要素を省略し、
    /// すべての出現キー構造を網羅したJSON配列文字列を生成します。
    /// </summary>
    public static string FormatConsecutiveStructures(IEnumerable<string> jsonStrings)
    {
        var resultList = new List<JsonNode>();
        string? lastSignature = null;
        int sameStructureCount = 0;
        int skippedCount = 0;

        void FlushSkipped()
        {
            if (skippedCount > 0)
            {
                resultList.Add(JsonValue.Create($"... [同一プロパティ構造の連続データ省略: {skippedCount:N0}件]"));
                skippedCount = 0;
            }
        }

        foreach (var jsonStr in jsonStrings)
        {
            if (string.IsNullOrWhiteSpace(jsonStr)) continue;

            JsonNode? node;
            try
            {
                node = JsonNode.Parse(jsonStr);
            }
            catch
            {
                continue;
            }

            if (node is null) continue;

            var signature = GetStructureSignature(node);

            // 直前と同じキー構造か判定
            if (signature == lastSignature)
            {
                sameStructureCount++;
                if (sameStructureCount > MaxConsecutiveSameStructure)
                {
                    skippedCount++;
                    continue;
                }
            }
            else
            {
                FlushSkipped();
                lastSignature = signature;
                sameStructureCount = 1;
            }

            // 長大文字列があれば切り詰め
            TruncateJsonNode(node);
            resultList.Add(node);
        }

        FlushSkipped();

        if (resultList.Count == 0)
        {
            return "[空]";
        }

        return JsonSerializer.Serialize(resultList, AppJsonSerializerOptions.Pretty);
    }

    /// <summary>
    /// JSONノードのプロパティ構造シグネチャを再帰的に生成（キーの網羅性を判定）
    /// </summary>
    private static string GetStructureSignature(JsonNode? node)
    {
        if (node is JsonObject obj)
        {
            var keys = obj.Select(kv => $"{kv.Key}:{GetStructureSignature(kv.Value)}")
                          .OrderBy(s => s, StringComparer.Ordinal);

            return "{" + string.Join(",", keys) + "}";
        }

        if (node is JsonArray arr)
        {
            var itemSignatures = arr.Select(GetStructureSignature).Distinct().OrderBy(s => s, StringComparer.Ordinal);
            return "[" + string.Join(",", itemSignatures) + "]";
        }

        return "val";
    }

    /// <summary>
    /// ボディデータの整形・省略処理
    /// </summary>
    public static string Format(string? body, bool truncate = true)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return "[空]";
        }

        try
        {
            var node = JsonNode.Parse(body);
            if (node is not null)
            {
                if (truncate)
                {
                    TruncateJsonNode(node);
                }
                return node.ToJsonString(AppJsonSerializerOptions.Pretty);
            }
        }
        catch { }

        return truncate ? TruncateString(body) : body;
    }

    /// <summary>
    /// JSONノード内の長大文字列および巨大配列の再帰的なカット処理
    /// </summary>
    public static void TruncateJsonNode(JsonNode? node)
    {
        if (node is JsonObject obj)
        {
            foreach (var property in obj.ToList())
            {
                if (property.Value is JsonValue val && val.TryGetValue(out string? text))
                {
                    if (text?.Length > MaxStringLength)
                    {
                        obj[property.Key] = TruncateString(text);
                    }
                }
                else
                {
                    TruncateJsonNode(property.Value);
                }
            }
        }
        else if (node is JsonArray arr)
        {
            int originalCount = arr.Count;
            bool shouldTruncate = originalCount > MaxArrayElements;
            int countToProcess = shouldTruncate ? MaxArrayElements : originalCount;

            // 先頭の保持対象要素に対して再帰的に切り詰めを適用
            for (int i = 0; i < countToProcess; i++)
            {
                if (arr[i] is JsonValue val && val.TryGetValue(out string? text))
                {
                    if (text?.Length > MaxStringLength)
                    {
                        arr[i] = TruncateString(text);
                    }
                }
                else
                {
                    TruncateJsonNode(arr[i]);
                }
            }

            // 要素数が上限を超えている場合、超過分を削除して省略表記を追加
            if (shouldTruncate)
            {
                while (arr.Count > MaxArrayElements)
                {
                    arr.RemoveAt(arr.Count - 1);
                }
                arr.Add(JsonValue.Create($"... [省略: 全{originalCount:N0}件]"));
            }
        }
    }

    /// <summary>
    /// 文字列が指定長を超えている場合の切り詰め処理
    /// </summary>
    public static string TruncateString(string text) =>
        text.Length <= MaxStringLength ? text : $"{text[..MaxStringLength]}... [省略: 全{text.Length:N0}文字]";
}