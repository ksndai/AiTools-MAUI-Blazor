namespace AiTools.Core.Services.DB;

/// <summary>
/// 保存された履歴を表すエンティティ
/// </summary>
public record History
{
    /// <summary>
    /// 識別子
    /// </summary>
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// タイトル
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// コンテンツ内容
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// 要約結果
    /// </summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>
    /// コメント分析結果
    /// </summary>
    public string CommentAnalysis { get; set; } = string.Empty;

    /// <summary>
    /// 対象ページの種類
    /// </summary>
    public AppPage Page { get; set; }

    /// <summary>
    /// 元のURL
    /// </summary>
    public string OriginalUrl { get; set; } = string.Empty;

    /// <summary>
    /// コンテンツの公開日時
    /// </summary>
    public DateTime? ContentPublishedAt { get; set; }

    /// <summary>
    /// YouTubeチャンネル名
    /// </summary>
    public string? YouTubeChannelName { get; set; }

    /// <summary>
    /// YouTube入力方法
    /// </summary>
    public YouTubeInputMethod? YouTubeInputMethod { get; set; }

    /// <summary>
    /// YouTubeコメント並び替え順
    /// </summary>
    public YouTubeCommentOrderType? YouTubeCommentOrder { get; set; }

    /// <summary>
    /// Yahooコメント並び替え順
    /// </summary>
    public YahooCommentOrderType? YahooCommentOrder { get; set; }

    /// <summary>
    /// Gemini文字起こしモード
    /// </summary>
    public GeminiTranscriptionMode? GeminiTranscriptionMode { get; set; }

    /// <summary>
    /// 字幕・文字起こしテキスト
    /// </summary>
    public string? Transcript { get; set; }

    /// <summary>
    /// AIモデル名
    /// </summary>
    public string? ModelName { get; set; }

    /// <summary>
    /// AIプロバイダーの種類
    /// </summary>
    public AiProviderType? ProviderType { get; set; }

    /// <summary>
    /// 保存日時
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// 関連するコメント一覧
    /// </summary>
    public ICollection<Comment> Comments { get; set; } = [];

    /// <summary>
    /// 関連する音声参照一覧
    /// </summary>
    public ICollection<AudioReference> AudioReferences { get; set; } = [];

    /// <summary>
    /// 関連するポッドキャスト対話一覧
    /// </summary>
    public ICollection<PodcastDialogue> PodcastDialogues { get; set; } = [];

    /// <summary>
    /// 関連するLLM実行ログ一覧
    /// </summary>
    public ICollection<LlmExecutionLog> LlmExecutionLogs { get; set; } = [];
}

/// <summary>
/// AI生成（LLM呼び出し）の実行ログを表すエンティティ
/// </summary>
public class LlmExecutionLog
{
    /// <summary>
    /// 識別子
    /// </summary>
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// 紐づく履歴の識別子
    /// </summary>
    public Guid HistoryId { get; set; }

    /// <summary>
    /// 紐づく履歴
    /// </summary>
    public History History { get; set; } = null!;

    /// <summary>
    /// タスクの種類
    /// </summary>
    public TaskType TaskType { get; set; }

    /// <summary>
    /// AIプロバイダーの種類
    /// </summary>
    public AiProviderType? ProviderType { get; set; }

    /// <summary>
    /// 実行時のAIモデル名
    /// </summary>
    public string? ModelName { get; set; }

    /// <summary>
    /// システムプロンプト
    /// </summary>
    public string? SystemPrompt { get; set; }

    /// <summary>
    /// ユーザープロンプト
    /// </summary>
    public string UserPrompt { get; set; } = string.Empty;

    /// <summary>
    /// AIからの出力テキスト
    /// </summary>
    public string OutputText { get; set; } = string.Empty;

    /// <summary>
    /// 思考プロセス（Thought）
    /// </summary>
    public string? Thought { get; set; }

    /// <summary>
    /// 試行回数
    /// </summary>
    public int? AttemptNumber { get; set; }

    /// <summary>
    /// 最大試行可能回数 (初回含む)
    /// </summary>
    public int? MaxAttempts { get; set; }

    /// <summary>
    /// 処理にかかった時間（ミリ秒）
    /// </summary>
    public long? ElapsedMilliseconds { get; set; }

    /// <summary>
    /// 実行日時
    /// </summary>
    public DateTime ExecutedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// 成功フラグ
    /// </summary>
    public bool IsSuccess { get; set; } = true;

    /// <summary>
    /// エラーメッセージ（失敗時）
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// 実際のHTTPリクエスト生JSON (整形済み)
    /// </summary>
    public string? RawRequestJson { get; set; }

    /// <summary>
    /// 実際のHTTPレスポンス生JSON (整形済み)
    /// </summary>
    public string? RawResponseJson { get; set; }
}

/// <summary>
/// 単一のコメントを表すエンティティ
/// </summary>
public class Comment
{
    /// <summary>
    /// 識別子
    /// </summary>
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// コメント本文
    /// </summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// ユーザーの種類
    /// </summary>
    public CommentUserType UserType { get; set; }

    /// <summary>
    /// 投稿者名
    /// </summary>
    public string? AuthorName { get; set; }

    /// <summary>
    /// 投稿者の肩書
    /// </summary>
    public string? AuthorTitle { get; set; }

    /// <summary>
    /// 投稿日時
    /// </summary>
    public DateTime? PostedAt { get; set; }

    /// <summary>
    /// 親コメントの識別子
    /// </summary>
    public int? ParentId { get; set; }

    /// <summary>
    /// 親コメント
    /// </summary>
    public Comment? Parent { get; set; }

    /// <summary>
    /// 返信コメント一覧
    /// </summary>
    public ICollection<Comment> Replies { get; set; } = [];

    /// <summary>
    /// いいね数
    /// </summary>
    public int LikeCount { get; set; }

    /// <summary>
    /// 並び順のインデックス
    /// </summary>
    public int OrderIndex { get; set; }

    /// <summary>
    /// 履歴の識別子
    /// </summary>
    public Guid HistoryId { get; set; }

    /// <summary>
    /// 履歴
    /// </summary>
    public History History { get; set; } = null!;
}

/// <summary>
/// ポッドキャスト風対話の単一の発言を表すエンティティ
/// </summary>
public class PodcastDialogue
{
    /// <summary>
    /// 識別子
    /// </summary>
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// 話者
    /// </summary>
    public Speaker Speaker { get; set; }

    /// <summary>
    /// 発言本文
    /// </summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// 並び順のインデックス
    /// </summary>
    public int OrderIndex { get; set; }

    /// <summary>
    /// 作成日時
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// 履歴の識別子
    /// </summary>
    public Guid HistoryId { get; set; }

    /// <summary>
    /// 履歴
    /// </summary>
    public History? History { get; set; }
}

/// <summary>
/// 履歴と音声ファイルを関連付ける中間エンティティ
/// </summary>
public class AudioReference
{
    /// <summary>
    /// 識別子
    /// </summary>
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// タスクの種類
    /// </summary>
    public TaskType TaskType { get; set; }

    /// <summary>
    /// 有効フラグ
    /// </summary>
    public bool IsEnabled { get; set; }

    /// <summary>
    /// 音声キャッシュの識別子
    /// </summary>
    public Guid AudioCacheId { get; set; }

    /// <summary>
    /// 音声キャッシュ
    /// </summary>
    public AudioCache AudioCache { get; set; } = null!;

    /// <summary>
    /// 履歴の識別子
    /// </summary>
    public Guid HistoryId { get; set; }

    /// <summary>
    /// 履歴
    /// </summary>
    public History History { get; set; } = null!;
}

/// <summary>
/// ローカルにキャッシュされた音声ファイルのメタデータを表すエンティティ
/// </summary>
public class AudioCache
{
    /// <summary>
    /// 識別子
    /// </summary>
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// 作成日時
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 再生時間
    /// </summary>
    public TimeSpan Duration { get; set; }
}