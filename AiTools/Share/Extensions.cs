namespace AiTools.Share;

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
/// ストレージサービスに関する拡張メソッドの提供
/// </summary>
public static class StorageServiceExtensions
{
    /// <summary>
    /// 最大保持件数
    /// </summary>
    private const int MaxHistory = 20;

    /// <summary>
    /// 重複排除および件数制限を適用した履歴項目の追加保存処理
    /// </summary>
    public static async Task AddHistoryItemAsync(
        this IStorageService storageService,
        string historyKey,
        string value,
        string displayName,
        CancellationToken ct = default)
    {
        // 入力値の検証
        if (string.IsNullOrWhiteSpace(value) || string.IsNullOrEmpty(historyKey))
        {
            return;
        }

        var cleanValue = value.Trim();
        var cleanDisplayName = displayName.Trim();

        // 履歴データの読み込み
        var historyList = await storageService.LoadAsync<List<HistoryItem>>(historyKey, ct) ?? [];

        // 重複データの削除
        historyList.RemoveAll(x => string.Equals(x.Value, cleanValue, StringComparison.OrdinalIgnoreCase));

        // 新規項目の挿入
        historyList.Insert(0, new HistoryItem(cleanValue, cleanDisplayName));

        // 件数制限の適用
        if (historyList.Count > MaxHistory)
        {
            historyList = [.. historyList.Take(MaxHistory)];
        }

        // 変更内容の保存
        await storageService.SaveAsync(historyKey, historyList, ct);
    }
}

/// <summary>
/// YouTube入力方法の拡張メソッド
/// </summary>
public static class YouTubeInputMethodExtensions
{
    /// <summary>
    /// 指定された入力方法が Gemini 限定かどうかを判定
    /// </summary>
    public static bool IsGeminiExclusive(this YouTubeInputMethod method)
    {
        return method switch
        {
            YouTubeInputMethod.GeminiApi => true,
            YouTubeInputMethod.Audio => true,
            _ => false
        };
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
    public const int MinimumRequiredCommentCount = 10;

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

/// <summary>
/// InteractionResponse の拡張メソッド群
/// </summary>
public static partial class InteractionResponseExtensions
{
    /// <summary>
    /// アノテーションから話者ラベル付き文字起こしテキストを生成
    /// </summary>
    public static string FormatTranscript(this IEnumerable<InteractionAnnotation>? annotations)
    {
        var validAnnotations = annotations?.Where(a => !string.IsNullOrEmpty(a.Text)).ToList();

        if (validAnnotations is null || validAnnotations.Count == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        string? currentSpeaker = null;

        foreach (var item in validAnnotations)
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

        var result = sb.ToString();
        return NormalizeTranscript(result);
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
    /// 文字起こしテキスト専用の正規化処理
    /// </summary>
    private static string NormalizeTranscript(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        // 改行コード統一
        text = text.Replace("\r\n", "\n").Replace("\r", "\n");

        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var sb = new StringBuilder();

        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                continue;
            }

            // 日本語を含む行のみ全角化
            bool hasJapanese = trimmed.Any(c =>
                (c >= '\u3040' && c <= '\u309F') ||
                (c >= '\u30A0' && c <= '\u30FF') ||
                (c >= '\u4E00' && c <= '\u9FFF'));

            if (hasJapanese)
            {
                trimmed = TextCleaner.NormalizeTextWidth(trimmed);
            }

            sb.AppendLine(trimmed);
        }

        return sb.ToString().Trim();
    }

    /// <summary>
    /// 話者インデックス抽出用の正規表現生成処理
    /// </summary>
    [GeneratedRegex(@"\d+")]
    private static partial Regex SpeakerRegex();
}

/// <summary>
/// 確認ダイアログ表示用の拡張メソッド
/// </summary>
public static class DialogServiceExtensions
{
    /// <summary>
    /// 確認ダイアログを表示し、ユーザーが確定操作を行ったかを返却します
    /// </summary>
    public static async Task<bool> ShowConfirmAsync(
        this IDialogService dialogService,
        string title,
        string message,
        string submitText = "OK",
        Color submitColor = Color.Primary,
        string detailText = "")
    {
        var parameters = new DialogParameters<ConfirmDialog>
        {
            { x => x.Message, message },
            { x => x.DetailText, detailText },
            { x => x.SubmitText, submitText },
            { x => x.SubmitColor, submitColor }
        };

        var dialog = await dialogService.ShowAsync<ConfirmDialog>(title, parameters);
        var result = await dialog.Result;
        return result is { Canceled: false };
    }
}

/// <summary>
/// ファイル保存機能用の拡張メソッド
/// </summary>
public static class FileSaverExtensions
{
    /// <summary>
    /// プラットフォームの初期ダウンロードパスを考慮してファイルを保存します
    /// </summary>
    public static Task<FileSaverResult> SaveToDownloadsAsync(
        this IFileSaver fileSaver,
        string fileName,
        Stream stream)
    {
        var initialPath = FileHelper.GetInitialDownloadPath();
        return !string.IsNullOrEmpty(initialPath)
            ? fileSaver.SaveAsync(initialPath, fileName, stream)
            : fileSaver.SaveAsync(fileName, stream);
    }
}