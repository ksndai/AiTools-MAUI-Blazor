namespace AiTools.Core.Share;

/// <summary>
/// DateTime の用途別フォーマット拡張メソッド
/// </summary>
public static class DateTimeExtensions
{
    private static readonly CultureInfo JaCulture = CultureInfo.GetCultureInfo("ja-JP");

    // --- 表示用 ---
    public static string ToDisplayString(this DateTime dt) => dt.ToString("yyyy年MM月dd日 HH:mm", JaCulture);
    public static string ToDisplayShortString(this DateTime dt) => dt.ToString("yyyy/MM/dd HH:mm", JaCulture);

    // --- プロンプト用 ---
    public static string ToPromptString(this DateTime dt) => dt.ToString("yyyy/MM/dd(ddd)", JaCulture);
    public static string ToPromptPodcastString(this DateTime dt) => dt.ToString("yyyy/MM/dd(ddd) H時", JaCulture);
    public static string ToPromptShortString(this DateTime dt) => dt.ToString("yyyy/MM/dd", JaCulture);

    // --- ファイル名用 ---
    public static string ToFileNameString(this DateTime dt) => dt.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);

    // --- ログ用 ---
    public static string ToLogString(this DateTime dt) => dt.ToString(LogConstants.LogDateTimeFormat, CultureInfo.InvariantCulture);
}

/// <summary>
/// HttpRequestMessageの拡張メソッドクラス
/// </summary>
public static class HttpRequestExtensions
{
    /// <summary>
    /// Google APIキーヘッダーを追加
    /// </summary>
    public static HttpRequestMessage AddGoogleApiKey(this HttpRequestMessage request, string apiKey)
    {
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.Add(HttpHeaderKeys.XGoogApiKey, apiKey);
        }
        return request;
    }

    /// <summary>
    /// OpenRouterの認証およびアプリ識別ヘッダーを追加
    /// </summary>
    public static HttpRequestMessage AddOpenRouterHeaders(
        this HttpRequestMessage request,
        string? apiKey = null)
    {
        // APIキー（Bearerトークン）の設定
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        const string appName = "AiTools";

        // OpenRouterダッシュボード表示用
        request.Headers.Add("X-OpenRouter-Title", appName);
        request.Headers.Add("HTTP-Referer", $"https://{appName.ToLower()}.local");

        return request;
    }

    /// <summary>
    /// オブジェクトをJSONにシリアライズしてContentに設定
    /// </summary>
    public static HttpRequestMessage WithJsonContent<T>(
        this HttpRequestMessage request,
        T value,
        JsonSerializerOptions? options = null)
    {
        request.Content = JsonContent.Create(value, options: options ?? AppJsonSerializerOptions.ApiCamelCase);
        return request;
    }

    /// <summary>
    /// ストリーミング受信用ヘッダーを構成
    /// </summary>
    public static HttpRequestMessage WithStreamingHeaders(this HttpRequestMessage request)
    {
        request.Headers.Accept.Clear();
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        request.Headers.AcceptEncoding.Clear();
        request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("identity"));

        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };

        return request;
    }
}

/// <summary>
/// タスク設定コレクションに対する拡張メソッド
/// </summary>
public static class ContentTaskExtensions
{
    /// <summary>
    /// 指定されたタスク種別のデフォルト再生速度を取得します。
    /// </summary>
    public static double GetPlaybackRate(this IEnumerable<ContentTaskSetting> tasks, TaskType? taskType)
    {
        if (taskType is null)
        {
            return 1.0;
        }

        var textType = TaskTypeLink.GetTextTaskType(taskType.Value);
        return tasks.FirstOrDefault(t => t.TaskType == textType)?.PlaybackRate ?? 1.0;
    }
}

public static class TextGenerationRequestExtensions
{
    public static void EnsureValid(this TextGenerationRequest request)
    {
        // 要素の存在確認
        if (request.ChatHistory.Count == 0)
        {
            throw new InvalidOperationException("会話履歴が空です。対話を開始するためのデータが必要です。");
        }

        // メッセージ内容の妥当性確認
        if (request.ChatHistory.Any(turn => turn is null || string.IsNullOrWhiteSpace(turn.Message)))
        {
            throw new InvalidOperationException("会話履歴に不適切なデータ（空のメッセージ、またはnull項目）が含まれています。");
        }

        // モデル名のチェック
        if (string.IsNullOrWhiteSpace(request.ModelName))
        {
            throw new InvalidOperationException("AIモデルが選択されていません。");
        }
    }
}

public static class TtsGenerationRequestExtensions
{
    public static void EnsureValid(this TtsGenerationRequest request)
    {
        // 要素の存在確認
        if (request.TextItems.Count == 0)
        {
            throw new InvalidOperationException("音声合成対象のテキストがありません。");
        }

        // 構成テキストの有効性確認
        if (request.TextItems.Any(item => item is null || string.IsNullOrWhiteSpace(item.ContentText)))
        {
            throw new InvalidOperationException("音声合成対象の中に、内容が空の項目、または不正なデータが含まれています。");
        }
    }
}

public static class SttGenerationRequestExtensions
{
    public static void EnsureValid(this SttGenerationRequest request)
    {
        // 入力データの必須チェック
        if (string.IsNullOrWhiteSpace(request.FilePath) || !File.Exists(request.FilePath) || string.IsNullOrEmpty(request.MimeType))
        {
            throw new InvalidOperationException($"{request.ProcessName}に必要なデータが不足しています。");
        }
    }
}

/// <summary>
/// コメントリストの検証用拡張クラス
/// </summary>
public static class CommentValidationExtensions
{
    /// <summary>
    /// 必要な最小コメント数
    /// </summary>
    public const int MinimumRequiredCommentCount = SettingsConstants.MinimumRequiredCommentCount;

    /// <summary>
    /// コメントの存在および必要件数を満たしているかを検証します。
    /// </summary>
    public static void EnsureSufficientComments(
        [NotNull] this IReadOnlyCollection<CommentData>? comments,
        int requiredCount = MinimumRequiredCommentCount,
        int maxCount = int.MaxValue)
    {
        if (comments is null || comments.Count == 0)
        {
            throw new InvalidOperationException("対象のコメントが存在しません。");
        }

        int effectiveCount = Math.Min(comments.Count, maxCount);
        if (effectiveCount < requiredCount)
        {
            throw new InvalidOperationException($"必要なコメント数が不足しています。({effectiveCount} < {requiredCount})");
        }
    }
}

/// <summary>
/// InteractionResponse の拡張メソッド群
/// </summary>
public static class InteractionResponseExtensions
{
    /// <summary>
    /// アノテーションから話者ラベル付き文字起こしテキストを生成
    /// </summary>
    public static string FormatTranscript(this IEnumerable<InteractionAnnotation>? annotations) =>
        TranscriptFormatter.Format(annotations?.Select(a => new TranscriptSegment(a.Speaker, a.Text)));
}
