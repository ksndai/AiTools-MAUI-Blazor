namespace AiTools.Services;

/// <summary>
/// HTTP通信の詳細ログを記録するメッセージハンドラー
/// </summary>
public class LoggingHandler(ILogger<LoggingHandler> logger) : DelegatingHandler
{
    /// <summary>
    /// ロガーインスタンス
    /// </summary>
    private readonly ILogger _logger = logger;

    /// <summary>
    /// HTTP要求送信時におけるログ記録および送受信の制御
    /// </summary>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        bool isDebugEnabled = _logger.IsEnabled(LogLevel.Debug);
        bool isErrorEnabled = _logger.IsEnabled(LogLevel.Error);

        // 応答データのスキップ判定およびキャプチャコンテナの取得
        bool skipByOption = request.Options.TryGetValue(HttpOptionsKeys.SkipBodyLogging, out var skip) && skip;
        bool hasCapture = request.Options.TryGetValue(HttpOptionsKeys.BodyCapture, out var capture) && capture is not null;

        // すべてのログ出力とキャプチャが不要な場合は即座にパススルー
        if (!isDebugEnabled && !isErrorEnabled && !hasCapture)
        {
            return await base.SendAsync(request, cancellationToken);
        }

        var stopwatch = Stopwatch.StartNew();
        string? sanitizedUrl = null;
        string? requestBodyLog = null;
        string? requestHeadersLog = null;

        // Debugログ有効またはキャプチャ要求時のみ送信前にリクエストボディとヘッダーを抽出
        if (isDebugEnabled || hasCapture)
        {
            requestBodyLog = await ExtractRequestBodyAsync(request.Content, hasCapture ? capture : null, cancellationToken);
            if (isDebugEnabled)
            {
                sanitizedUrl = NetworkLogHelper.SanitizeUrl(request.RequestUri?.AbsoluteUri ?? "");
                requestHeadersLog = NetworkLogHelper.FormatHeaders(request.Headers, request.Content?.Headers);
                _logger.LogDebug("HTTP要求: {Method} {FullUrl}\nヘッダー: {Headers}\nボディ: {Body}",
                    request.Method, sanitizedUrl, requestHeadersLog, requestBodyLog);
            }
        }

        // HTTPリクエストの送信処理
        HttpResponseMessage response;
        try
        {
            response = await base.SendAsync(request, cancellationToken);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            if (isErrorEnabled)
            {
                sanitizedUrl ??= NetworkLogHelper.SanitizeUrl(request.RequestUri?.AbsoluteUri ?? "");
                requestHeadersLog ??= NetworkLogHelper.FormatHeaders(request.Headers, request.Content?.Headers);
                requestBodyLog ??= await TryExtractRequestBodyOnErrorAsync(request.Content);

                _logger.LogError(ex, "HTTP要求失敗: {Method} {FullUrl} ({Duration}ms)\nヘッダー: {Headers}\nボディ: {Body}",
                    request.Method, sanitizedUrl, stopwatch.ElapsedMilliseconds, requestHeadersLog, requestBodyLog);
            }
            throw;
        }

        stopwatch.Stop();

        bool isDebugLevel = response.IsSuccessStatusCode ||
            (response.StatusCode == HttpStatusCode.NotFound &&
             request.Options.TryGetValue(HttpOptionsKeys.Suppress404ErrorLog, out var suppress) && suppress);

        bool shouldLogResponse = isDebugLevel ? isDebugEnabled : isErrorEnabled;

        // ログ出力もキャプチャも不要な場合はレスポンスボディ読み込みを完全にスキップ
        if (!shouldLogResponse && !hasCapture)
        {
            return response;
        }

        sanitizedUrl ??= NetworkLogHelper.SanitizeUrl(request.RequestUri?.AbsoluteUri ?? "");
        bool isEventStream = response.Content?.Headers.ContentType?.MediaType == "text/event-stream";
        string responseHeadersLog = shouldLogResponse
            ? NetworkLogHelper.FormatHeaders(response.Headers, response.Content?.Headers)
            : string.Empty;
        string responseBodyLog;

        // ストリーミング通信時のラップおよび開始ログ処理
        if (isEventStream && response.IsSuccessStatusCode)
        {
            responseBodyLog = NetworkLogHelper.StreamingResponseStarted;
            await HandleStreamingResponseAsync(response, sanitizedUrl, responseHeadersLog, isDebugEnabled, hasCapture ? capture : null, cancellationToken);
        }
        // スキップ対象通信時のボディ読み込みバイパス処理
        else if (skipByOption && response.IsSuccessStatusCode)
        {
            long? contentLength = response.Content?.Headers.ContentLength;
            responseBodyLog = NetworkLogHelper.FormatSkippedResponseBody(contentLength);
        }
        else if (response.Content is not null)
        {
            // ログ無効かつキャプチャ対象外のバイナリ応答は読み込みをスキップ
            if (!shouldLogResponse && !IsTextBased(response.Content.Headers.ContentType?.MediaType))
            {
                return response;
            }

            responseBodyLog = await HandleBufferedResponseAsync(response, hasCapture ? capture : null, cancellationToken);
        }
        else
        {
            responseBodyLog = NetworkLogHelper.NoBody;
        }

        // 応答結果のログ記録処理
        if (shouldLogResponse)
        {
            if (!isDebugLevel)
            {
                requestHeadersLog ??= NetworkLogHelper.FormatHeaders(request.Headers, request.Content?.Headers);
                requestBodyLog ??= await TryExtractRequestBodyOnErrorAsync(request.Content);
            }

            LogResponse(
                response,
                isDebugLevel,
                sanitizedUrl,
                stopwatch.ElapsedMilliseconds,
                requestHeadersLog ?? string.Empty,
                requestBodyLog ?? NetworkLogHelper.NoBody,
                responseHeadersLog,
                responseBodyLog);
        }

        return response;
    }

    /// <summary>
    /// エラー発生時におけるリクエストボディの遅延抽出（読み取り不可時はフォールバック）
    /// </summary>
    private static async Task<string> TryExtractRequestBodyOnErrorAsync(HttpContent? content)
    {
        if (content is null)
        {
            return NetworkLogHelper.NoBody;
        }

        try
        {
            return await ExtractRequestBodyAsync(content, capture: null, CancellationToken.None);
        }
        catch (Exception)
        {
            return "[送信済みのため読み取り不可]";
        }
    }

    /// <summary>
    /// リクエストボディのログ用テキスト抽出とキャプチャ格納
    /// </summary>
    private static async Task<string> ExtractRequestBodyAsync(HttpContent? content, HttpBodyCapture? capture, CancellationToken cancellationToken)
    {
        if (content is null)
        {
            return NetworkLogHelper.NoBody;
        }

        var mediaType = content.Headers.ContentType?.MediaType;
        if (!IsTextBased(mediaType))
        {
            return $"[バイナリデータ: {mediaType}]";
        }

        var rawText = await content.ReadAsStringAsync(cancellationToken);
        var formattedBody = JsonLogFormatter.Format(rawText, truncate: true);

        capture?.RequestBody = formattedBody;

        return formattedBody;
    }

    /// <summary>
    /// ストリーミングレスポンスのラップと完了時ログの構成
    /// </summary>
    private async Task HandleStreamingResponseAsync(
        HttpResponseMessage response,
        string sanitizedUrl,
        string responseHeadersLog,
        bool isDebugEnabled,
        HttpBodyCapture? capture,
        CancellationToken cancellationToken)
    {
        if (response.Content is null)
        {
            return;
        }

        var originalContent = response.Content;
        var totalStopwatch = Stopwatch.StartNew();
        var originalStream = await originalContent.ReadAsStreamAsync(cancellationToken);

        // 旧HttpContentはストリームを所有しているため、LoggingStreamのDispose時にまとめて解放する
        var loggingStream = new LoggingStream(originalStream, rawStreamText =>
        {
            totalStopwatch.Stop();

            string formattedStreamBody = SseStreamHelper.FormatEventStreamBody(rawStreamText);

            if (isDebugEnabled)
            {
                _logger.LogDebug("HTTPストリーミング完了: {StatusCode} {FullUrl} (総所要時間: {Duration}ms)\nヘッダー: {Headers}\nボディ: {Body}",
                    (int)response.StatusCode, sanitizedUrl, totalStopwatch.ElapsedMilliseconds, responseHeadersLog, formattedStreamBody);
            }

            capture?.ResponseBody = formattedStreamBody;
        }, ownerContent: originalContent);

        var newContent = new StreamContent(loggingStream);
        CopyContentHeaders(originalContent.Headers, newContent.Headers);
        response.Content = newContent;
    }

    /// <summary>
    /// 通常バッファリングレスポンスの処理と再ラップ
    /// </summary>
    private static async Task<string> HandleBufferedResponseAsync(
        HttpResponseMessage response,
        HttpBodyCapture? capture,
        CancellationToken cancellationToken)
    {
        var originalContent = response.Content!;
        var fullResponseBytes = await originalContent.ReadAsByteArrayAsync(cancellationToken);
        var mediaType = originalContent.Headers.ContentType?.MediaType;
        string responseBodyLog;

        if (!IsTextBased(mediaType))
        {
            responseBodyLog = $"[バイナリデータ: {mediaType}]";
        }
        else
        {
            var bodyString = Encoding.UTF8.GetString(fullResponseBytes);
            var formattedBody = JsonLogFormatter.Format(bodyString, truncate: true);
            responseBodyLog = formattedBody;

            capture?.ResponseBody = formattedBody;
        }

        // レスポンスコンテンツの復元処理と旧HttpContentの確実な破棄
        var newContent = new ByteArrayContent(fullResponseBytes);
        CopyContentHeaders(originalContent.Headers, newContent.Headers);
        response.Content = newContent;
        originalContent.Dispose();

        return responseBodyLog;
    }

    /// <summary>
    /// HTTP応答のログ出力
    /// </summary>
    private void LogResponse(
        HttpResponseMessage response,
        bool isDebugLevel,
        string sanitizedUrl,
        long elapsedMilliseconds,
        string requestHeadersLog,
        string requestBodyLog,
        string responseHeadersLog,
        string responseBodyLog)
    {
        if (isDebugLevel)
        {
            _logger.LogDebug("HTTP応答: {StatusCode} {FullUrl} ({Duration}ms)\nヘッダー: {Headers}\nボディ: {Body}",
                (int)response.StatusCode, sanitizedUrl, elapsedMilliseconds, responseHeadersLog, responseBodyLog);
        }
        else
        {
            _logger.LogError("HTTP応答: {StatusCode} {FullUrl} ({Duration}ms)\n要求ヘッダー: {ReqHeaders}\n要求ボディ: {ReqBody}\n応答ヘッダー: {ResHeaders}\n応答ボディ: {ResBody}",
                (int)response.StatusCode, sanitizedUrl, elapsedMilliseconds,
                requestHeadersLog, requestBodyLog,
                responseHeadersLog, responseBodyLog);
        }
    }

    /// <summary>
    /// コンテンツヘッダーの全項目コピー
    /// </summary>
    private static void CopyContentHeaders(HttpContentHeaders source, HttpContentHeaders destination)
    {
        foreach (var header in source)
        {
            destination.TryAddWithoutValidation(header.Key, header.Value);
        }
    }

    /// <summary>
    /// メディアタイプを基にしたテキスト判定
    /// </summary>
    private static bool IsTextBased(string? mediaType) =>
        !string.IsNullOrEmpty(mediaType) && (
            mediaType.StartsWith("text/", StringComparison.OrdinalIgnoreCase) ||
            mediaType.Contains("json", StringComparison.OrdinalIgnoreCase) ||
            mediaType.Contains("xml", StringComparison.OrdinalIgnoreCase) ||
            mediaType.Contains("form-urlencoded", StringComparison.OrdinalIgnoreCase));
}