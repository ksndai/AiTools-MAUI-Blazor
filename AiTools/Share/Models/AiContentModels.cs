namespace AiTools.Share.Models;

/// <summary>
/// 音声生成対象のテキスト項目
/// </summary>
public record TextItem(Speaker Speaker, string ContentText);

/// <summary>
/// 対話における一往復のデータ構成
/// </summary>
public record ChatTurn(ChatRole Role, string Message);

/// <summary>
/// 動画コメントの構成情報
/// </summary>
public record CommentData(
    string Text,
    CommentUserType UserType = CommentUserType.Normal,
    string? AuthorName = null,
    string? AuthorTitle = null,
    DateTime? PostedAt = null,
    List<CommentData>? Replies = null,
    int LikeCount = 0
)
{
    /// <summary>
    /// 投稿者表示名の取得
    /// </summary>
    public string GetAuthorDisplay() => UserType switch
    {
        CommentUserType.Expert => $"{AuthorName}（{AuthorTitle}）",
        CommentUserType.Author => $"動画投稿者",
        _ => ""
    };

    /// <summary>
    /// プロンプト用投稿者名の取得
    /// </summary>
    public string GetAuthorPrompt() => UserType switch
    {
        CommentUserType.Expert => $"専門家:{AuthorName}({AuthorTitle})",
        CommentUserType.Author => $"動画投稿者本人",
        _ => ""
    };

    /// <summary>
    /// 投稿日時の表示文字列取得
    /// </summary>
    public string GetDateDisplay() => PostedAt?.ToDisplayShortString() ?? "";
}

/// <summary>
/// AI処理用アップロードコンテンツの抽象基底
/// </summary>
public closed record UploadedContent;

/// <summary>
/// 字幕コンテンツの情報
/// </summary>
public sealed record SubtitleContent(string Subtitles) : UploadedContent;

/// <summary>
/// YouTubeURLコンテンツの情報
/// </summary>
public sealed record YouTubeUrlContent(string Url) : UploadedContent;

/// <summary>
/// 音声コンテンツの情報
/// </summary>
public sealed record AudioContent(string FilePath, string MimeType) : UploadedContent;

/// <summary>
/// ポッドキャスト用JSONのルートデータ
/// </summary>
public class JsonPodcastRoot
{
    /// <summary>
    /// JSONキーの定義
    /// </summary>
    public static class Keys
    {
        /// <summary>
        /// 対話リストのキー
        /// </summary>
        public const string Dialogues = "dialogues";
    }

    /// <summary>
    /// 対話リスト
    /// </summary>
    [JsonPropertyName(Keys.Dialogues)]
    public List<JsonDialogue>? Dialogues { get; set; }
}

/// <summary>
/// ポッドキャスト用JSONの対話データ
/// </summary>
public class JsonDialogue
{
    /// <summary>
    /// JSONキーの定義
    /// </summary>
    public static class Keys
    {
        /// <summary>
        /// 進捗情報のキー
        /// </summary>
        public const string Progress = "progress";

        /// <summary>
        /// 話者のキー
        /// </summary>
        public const string Speaker = "speaker";

        /// <summary>
        /// セリフ内容のキー
        /// </summary>
        public const string Dialogue = "dialogue";
    }

    /// <summary>
    /// 進捗情報
    /// </summary>
    [JsonPropertyName(Keys.Progress)]
    public string? Progress { get; set; }

    /// <summary>
    /// 話者
    /// </summary>
    [JsonPropertyName(Keys.Speaker)]
    public string? Speaker { get; set; }

    /// <summary>
    /// セリフ内容
    /// </summary>
    [JsonPropertyName(Keys.Dialogue)]
    public string? Dialogue { get; set; }
}

/// <summary>
/// LLMへのリクエストログを保持するレコード
/// </summary>
public record LlmRequestLogDto(
    string Timestamp,
    string Type,
    string ProcessName,
    string Provider,
    string Model,
    string? SystemPrompt,
    List<LlmChatTurnDto> ChatHistory
);

/// <summary>
/// チャットにおける一往復の対話データを保持するレコード
/// </summary>
public record LlmChatTurnDto(string Role, string Message);

/// <summary>
/// LLMからのレスポンスログを保持するレコード
/// </summary>
public record LlmResponseLogDto(
    string Timestamp,
    string Type,
    string ProcessName,
    string ElapsedTime,
    string Response,

    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Thought = null
);

/// <summary>
/// LLM処理におけるエラーログを保持するレコード
/// </summary>
public record LlmErrorLogDto(
    string Timestamp,
    string Type,
    string ProcessName,
    string ElapsedTime,
    string ErrorMessage,
    string? StackTrace
);

/// <summary>
/// テキスト生成の最終結果
/// </summary>
public record TextGenerationResult(string Text, string? Thought = null);

/// <summary>
/// LLMの実行・試行結果を記録するためのコンテキスト
/// </summary>
public record LlmLogContext(
    TextGenerationRequest Request,
    long ElapsedMilliseconds,
    int AttemptNumber,
    int MaxAttempts,
    string? ResponseText = null,
    string? Thought = null,
    Exception? Exception = null,
    string? RawRequestJson = null,
    string? RawResponseJson = null
);

/// <summary>
/// LLM実行ログの転送・表示用DTO
/// </summary>
public record LlmLogDto(
    Guid Id,
    Guid HistoryId,
    TaskType TaskType,
    AiProviderType? ProviderType,
    string? ModelName,
    string? SystemPrompt,
    string UserPrompt,
    string OutputText,
    string? Thought,
    int? AttemptNumber,
    int? MaxAttempts,
    long? ElapsedMilliseconds,
    DateTime ExecutedAt,
    bool IsSuccess,
    string? ErrorMessage,

    [property: JsonConverter(typeof(RawJsonConverter))]
    string? RawRequestJson = null,

    [property: JsonConverter(typeof(RawJsonConverter))]
    string? RawResponseJson = null
);

/// <summary>
/// 文字列プロパティを文字列リテラルではなく、生のJSONオブジェクトとして展開させることを示す属性
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class JsonRawValueAttribute : Attribute;