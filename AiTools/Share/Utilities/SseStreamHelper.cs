namespace AiTools.Share.Utilities;

/// <summary>
/// Server-Sent Events (SSE) ストリーミングデータの解析およびエラー検出の提供
/// </summary>
public static class SseStreamHelper
{
    /// <summary>
    /// 完了マーカーの定義
    /// </summary>
    private const string DoneMarker = "[DONE]";

    /// <summary>
    /// データプレフィックスの定義
    /// </summary>
    private const string DataPrefix = "data:";

    /// <summary>
    /// エラーキーパターンの定義
    /// </summary>
    private const string ErrorKeyPattern = "\"error\"";

    /// <summary>
    /// デフォルトエラーメッセージの定義
    /// </summary>
    private const string DefaultErrorMessage = "ストリーム処理中にエラーが発生しました。";

    /// <summary>
    /// ストリームからのJSON行の順次読み出しとエラー検出
    /// </summary>
    public static async IAsyncEnumerable<string> ReadJsonLinesAsync(
        Stream stream,
        string providerName,
        [EnumeratorCancellation] CancellationToken token = default)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);
        string? line;
        var dataBuffer = new StringBuilder();

        while ((line = await reader.ReadLineAsync(token)) is not null)
        {
            token.ThrowIfCancellationRequested();

            var lineSpan = line.AsSpan().Trim();

            // イベント区切りの空行検出時のデータ処理
            if (lineSpan.IsEmpty)
            {
                if (TryFlushBuffer(dataBuffer, out var jsonData, out var isDone))
                {
                    if (isDone)
                    {
                        yield break;
                    }

                    CheckAndThrowIfError(jsonData, providerName);
                    yield return jsonData!;
                }

                continue;
            }

            // コメント行のスキップ処理
            if (lineSpan.StartsWith(':'))
            {
                continue;
            }

            // データプレフィックスの解析処理
            if (lineSpan.StartsWith(DataPrefix, StringComparison.OrdinalIgnoreCase))
            {
                // 複数行対応によるデータバッファへの追加処理
                var valueSpan = lineSpan[DataPrefix.Length..].TrimStart();
                dataBuffer.Append(valueSpan).Append('\n');
            }
            else if (lineSpan.StartsWith('{') && dataBuffer.Length == 0)
            {
                // プレフィックスなし生JSONのフォールバック処理
                var jsonFallback = lineSpan.ToString();
                CheckAndThrowIfError(jsonFallback, providerName);
                yield return jsonFallback;
            }
        }

        // ストリーム終端における残存データの処理
        if (TryFlushBuffer(dataBuffer, out var trailingData, out var trailingIsDone) && !trailingIsDone)
        {
            CheckAndThrowIfError(trailingData, providerName);
            yield return trailingData!;
        }
    }

    /// <summary>
    /// JSON文字列内のエラー検証と例外の送出
    /// </summary>
    public static void CheckAndThrowIfError(string? jsonData, string providerName)
    {
        if (string.IsNullOrWhiteSpace(jsonData))
        {
            return;
        }

        // エラーキー未含有時の早期リターン処理
        if (!jsonData.Contains(ErrorKeyPattern, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            if (JsonNode.Parse(jsonData) is not JsonObject rootObj)
            {
                return;
            }

            var errorNode = FindErrorNode(rootObj);
            if (errorNode is null)
            {
                return;
            }

            var errorInfo = ExtractErrorInfo(errorNode);
            var httpStatus = ResolveHttpStatusCode(errorInfo.Code, errorInfo.Status);

            throw new HttpRequestException($"{providerName} APIエラー: {errorInfo.Message}", null, httpStatus);
        }
        catch (JsonException)
        {
            // JSONパース失敗時の例外無効化処理
        }
    }

    /// <summary>
    /// バッファに蓄積されたデータの文字列としてのフラッシュ
    /// </summary>
    private static bool TryFlushBuffer(
        StringBuilder buffer,
        out string? jsonData,
        out bool isDone)
    {
        jsonData = null;
        isDone = false;

        if (buffer.Length == 0)
        {
            return false;
        }

        jsonData = buffer.ToString().Trim();
        buffer.Clear();

        // 空データの場合は処理スキップ
        if (string.IsNullOrWhiteSpace(jsonData))
        {
            return false;
        }

        if (string.Equals(jsonData, DoneMarker, StringComparison.OrdinalIgnoreCase))
        {
            isDone = true;
            return true;
        }

        return true;
    }

    /// <summary>
    /// エラー関連ノードの探索
    /// </summary>
    private static JsonNode? FindErrorNode(JsonObject root)
    {
        return root["error"]
            ?? root["interaction"]?["error"]
            ?? (root["interaction"]?["errors"] is JsonArray { Count: > 0 } interactionErrors ? interactionErrors[0] : null)
            ?? (root["errors"] is JsonArray { Count: > 0 } rootErrors ? rootErrors[0] : null);
    }

    /// <summary>
    /// エラーノードからのエラー情報抽出
    /// </summary>
    private static ErrorInfo ExtractErrorInfo(JsonNode errorNode)
    {
        string? message = null;
        string? code = null;
        string? status = null;

        if (errorNode is JsonObject errorObj)
        {
            // 型の不一致による例外を防止するための安全な値取得
            message = errorObj["message"]?.ToString();
            code = errorObj["code"]?.ToString();
            status = errorObj["status"]?.ToString();
        }
        else if (errorNode is JsonValue val)
        {
            message = val.ToString();
        }

        if (string.IsNullOrWhiteSpace(message) && !string.IsNullOrWhiteSpace(status))
        {
            message = status;
        }

        message = !string.IsNullOrWhiteSpace(message) ? message : DefaultErrorMessage;

        return new ErrorInfo(message, code, status);
    }

    /// <summary>
    /// エラーコードとステータスからのHTTPステータスコードの解決
    /// </summary>
    private static HttpStatusCode? ResolveHttpStatusCode(string? codeStr, string? statusStr)
    {
        // ステータスコードの数値判定処理
        if (int.TryParse(codeStr, out int codeVal) && Enum.IsDefined(typeof(HttpStatusCode), codeVal))
        {
            return (HttpStatusCode)codeVal;
        }

        // 503 Service Unavailableステータスの判定処理
        if (string.Equals(statusStr, "UNAVAILABLE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(codeStr, "server_error", StringComparison.OrdinalIgnoreCase))
        {
            return HttpStatusCode.ServiceUnavailable;
        }

        // 429 Too Many Requestsステータスの判定処理
        if (string.Equals(statusStr, "RESOURCE_EXHAUSTED", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(codeStr, "rate_limit_exceeded", StringComparison.OrdinalIgnoreCase))
        {
            return HttpStatusCode.TooManyRequests;
        }

        return null;
    }

    /// <summary>
    /// エラー解析結果の保持
    /// </summary>
    private readonly record struct ErrorInfo(string Message, string? Code, string? Status);

    /// <summary>
    /// SSEイベントストリームのテキスト整形
    /// </summary>
    public static string FormatEventStreamBody(string rawStreamText)
    {
        if (string.IsNullOrWhiteSpace(rawStreamText))
        {
            return NetworkLogHelper.NoBody;
        }

        var dataChunks = ExtractJsonChunks(rawStreamText);

        // 連続構造におけるデータの抽出と整形処理
        if (dataChunks.Count > 0)
        {
            return JsonLogFormatter.FormatConsecutiveStructures(dataChunks);
        }

        // データ行不在時におけるフォールバック処理
        return FormatFallback(rawStreamText);
    }

    /// <summary>
    /// SSE生テキストから有効なJSONデータチャンクのリストを抽出
    /// </summary>
    public static List<string> ExtractJsonChunks(string rawStreamText)
    {
        var dataChunks = new List<string>();
        var currentDataBuffer = new StringBuilder();

        foreach (var rawLine in rawStreamText.AsSpan().EnumerateLines())
        {
            var trimmed = rawLine.Trim();

            // イベント区切りの空行の検出
            if (trimmed.IsEmpty)
            {
                if (TryFlushBuffer(currentDataBuffer, out var chunk, out var isDone) && !isDone)
                {
                    dataChunks.Add(chunk!);
                }

                continue;
            }

            // コメント行のスキップ処理
            if (trimmed.StartsWith(':'))
            {
                continue;
            }

            // データプレフィックスの判定処理
            if (trimmed.StartsWith(DataPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var dataContent = trimmed[DataPrefix.Length..].TrimStart();
                currentDataBuffer.Append(dataContent).Append('\n');
            }
            else if (trimmed.StartsWith('{') && currentDataBuffer.Length == 0)
            {
                // プレフィックスなし生JSONのチャンク収集処理
                dataChunks.Add(trimmed.ToString());
            }
        }

        if (TryFlushBuffer(currentDataBuffer, out var trailingChunk, out var trailingIsDone) && !trailingIsDone)
        {
            dataChunks.Add(trailingChunk!);
        }

        return dataChunks;
    }

    /// <summary>
    /// データ行不在時におけるコメント行の除去とログ整形
    /// </summary>
    private static string FormatFallback(string rawStreamText)
    {
        var nonCommentLines = new List<string>();

        foreach (var rawLine in rawStreamText.AsSpan().EnumerateLines())
        {
            var trimmed = rawLine.Trim();
            if (trimmed.IsEmpty || trimmed.StartsWith(':'))
            {
                continue;
            }

            nonCommentLines.Add(trimmed.ToString());
        }

        var cleanedText = string.Join("\n", nonCommentLines).Trim();
        if (!string.IsNullOrEmpty(cleanedText))
        {
            return JsonLogFormatter.Format(cleanedText, truncate: true);
        }

        return JsonLogFormatter.Format(rawStreamText, truncate: true);
    }
}