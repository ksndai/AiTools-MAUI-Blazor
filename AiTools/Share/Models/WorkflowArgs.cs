namespace AiTools.Share.Models;

/// <summary>
/// 音声付きテキスト生成引数の保持
/// </summary>
public record TextWithAudioArgs(
    TaskType TargetTaskType,
    IGenerationState State
) : IStatefulArgs<IGenerationState>
{
    /// <summary>
    /// ワークフローキーの取得
    /// </summary>
    public WorkflowKey Key => new(State.HistoryId, TargetTaskType, State.Page);
}

/// <summary>
/// 外部テキスト取り込み（音声付き）引数の保持
/// </summary>
public record ImportTextWithAudioArgs(
    TaskType TargetTaskType,
    IGenerationState State,
    string? TextContent = null,
    List<DialogueEntry>? PodcastDialogues = null
) : IStatefulArgs<IGenerationState>
{
    /// <summary>
    /// ワークフローキーの取得
    /// </summary>
    public WorkflowKey Key => new(State.HistoryId, TargetTaskType, State.Page);
}

/// <summary>
/// 音声生成引数の保持
/// </summary>
public class AudioArgs : IWorkflowArgs, IStatefulArgs<IAudioState>
{
    /// <summary>
    /// ワークフローキーの取得
    /// </summary>
    public WorkflowKey Key => new(Id, TaskType, Page);

    /// <summary>
    /// テキストアイテム要素の取得または設定
    /// </summary>
    public List<TextItem> TextItems { get; set; } = [];

    /// <summary>
    /// 処理名の取得または設定
    /// </summary>
    public string ProcessName { get; set; } = string.Empty;

    /// <summary>
    /// 識別子の取得または設定
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// アプリケーションページ種別の取得または設定
    /// </summary>
    public AppPage Page { get; set; }

    /// <summary>
    /// タスク種別の取得または設定
    /// </summary>
    public TaskType TaskType { get; set; }

    /// <summary>
    /// 音声状態の取得または設定
    /// </summary>
    public required IAudioState State { get; set; }
}

/// <summary>
/// コメント分析引数の保持
/// </summary>
public record CommentAnalysisArgs(IGenerationState State, TaskType TaskType) : IStatefulArgs<IGenerationState>
{
    /// <summary>
    /// ワークフローキーの取得
    /// </summary>
    public WorkflowKey Key => new(State.HistoryId, TaskType, State.Page);
}

/// <summary>
/// コンテンツ取得引数の保持
/// </summary>
public record ContentFetchArgs(IGenerationState State) : IStatefulArgs<IGenerationState>
{
    /// <summary>
    /// ワークフローキーの取得
    /// </summary>
    public WorkflowKey Key => new(State.HistoryId, TaskType.GetContent, State.Page);
}

/// <summary>
/// ポッドキャスト引数の保持
/// </summary>
public record PodcastArgs(IGenerationState State, TaskType TaskType) : IStatefulArgs<IGenerationState>
{
    /// <summary>
    /// ワークフローキーの取得
    /// </summary>
    public WorkflowKey Key => new(State.HistoryId, TaskType, State.Page);
}

/// <summary>
/// 音声認識ワークフロー引数の保持
/// </summary>
public record SttWorkflowArgs(string VideoId, YouTubePageState State, TaskType TaskType) : IStatefulArgs<YouTubePageState>
{
    /// <summary>
    /// ワークフローキーの取得
    /// </summary>
    public WorkflowKey Key => new(State.HistoryId, TaskType, State.Page);
}

/// <summary>
/// 要約生成引数の保持
/// </summary>
public record SummaryArgs(
    IGenerationState State,
    TaskType TaskType) : IStatefulArgs<IGenerationState>
{
    /// <summary>
    /// ワークフローキーの取得
    /// </summary>
    public WorkflowKey Key => new(State.HistoryId, TaskType, State.Page);
}

/// <summary>
/// Yahooニュースワークフロー引数の保持
/// </summary>
public record YahooNewsWorkflowArgs(
    YahooPageState State
) : IStatefulArgs<YahooPageState>
{
    /// <summary>
    /// ワークフローキーの取得
    /// </summary>
    public WorkflowKey Key => new(State.HistoryId, TaskType.GetContent, State.Page);
}

/// <summary>
/// YouTube音声ワークフロー引数の保持
/// </summary>
public record YouTubeAudioWorkflowArgs(string VideoId, YouTubePageState State, TaskType TaskType) : IStatefulArgs<YouTubePageState>
{
    /// <summary>
    /// ワークフローキーの取得
    /// </summary>
    public WorkflowKey Key => new(State.HistoryId, TaskType, State.Page);
}

/// <summary>
/// YouTubeデータ取得引数の保持
/// </summary>
public record YouTubeFetchArgs(
    YouTubePageState State
) : IStatefulArgs<YouTubePageState>
{
    /// <summary>
    /// ワークフローキーの取得
    /// </summary>
    public WorkflowKey Key => new(State.HistoryId, TaskType.GetContent, State.Page);
}

/// <summary>
/// YouTube字幕取得ワークフロー引数の保持
/// </summary>
public record YouTubeSubtitleWorkflowArgs(string VideoId, YouTubePageState State, TaskType TaskType) : IStatefulArgs<YouTubePageState>
{
    /// <summary>
    /// ワークフローキーの取得
    /// </summary>
    public WorkflowKey Key => new(State.HistoryId, TaskType, State.Page);
}

/// <summary>
/// テキスト生成リクエスト情報の保持
/// </summary>
public record TextGenerationRequest : IRetryableRequest
{
    /// <summary>
    /// ワークフロー識別用の複合キー
    /// </summary>
    public WorkflowKey? Key { get; init; }

    /// <summary>
    /// 生成AI用会話履歴の取得または設定
    /// </summary>
    public List<ChatTurn> ChatHistory { get; init; } = [];

    /// <summary>
    /// システムプロンプトの取得または設定
    /// </summary>
    public string SystemPrompt { get; init; } = string.Empty;

    /// <summary>
    /// アップロード対象コンテンツの取得または設定
    /// </summary>
    public UploadedContent? ContentToUpload { get; init; }

    /// <summary>
    /// 出力形式定義用スキーマの取得または設定
    /// </summary>
    public Schema? Schema { get; init; } = null;

    /// <summary>
    /// 進捗状況報告用アクションの取得または設定
    /// </summary>
    public Func<string, Task>? ReportProgressAction { get; set; }

    /// <summary>
    /// 実行中処理の名称の取得または設定
    /// </summary>
    public string ProcessName { get; init; } = "テキスト生成";

    /// <summary>
    /// 指定モデル名の取得または設定
    /// </summary>
    public string ModelName { get; init; } = string.Empty;

    /// <summary>
    /// 指定AIプロバイダー種別の取得または設定
    /// </summary>
    public AiProviderType ProviderType { get; init; }

    /// <summary>
    /// 思考レベル
    /// </summary>
    public AiThinkingLevel? ThinkingLevel { get; init; }

    /// <summary>
    /// HTTP通信の生ボディキャプチャ用コンテナ
    /// </summary>
    public HttpBodyCapture? BodyCapture { get; init; }
}

/// <summary>
/// 音声テキスト化リクエスト情報の保持
/// </summary>
public record SttGenerationRequest : IRetryableRequest
{
    /// <summary>
    /// 指定モデル名の取得または設定
    /// </summary>
    public string ModelName { get; init; } = string.Empty;

    /// <summary>
    /// 文字起こしモードの取得または設定
    /// </summary>
    public GeminiTranscriptionMode TranscriptionMode { get; init; } = GeminiTranscriptionMode.Smart;

    /// <summary>
    /// 音声ファイルパスの取得または設定
    /// </summary>
    public string FilePath { get; init; } = string.Empty;

    /// <summary>
    /// MIMEタイプの取得または設定
    /// </summary>
    public string MimeType { get; init; } = string.Empty;

    /// <summary>
    /// 進捗状況報告用非同期コールバックの取得または設定
    /// </summary>
    public Func<string, Task>? ReportProgressAction { get; set; }

    /// <summary>
    /// 実行中処理の名称の取得または設定
    /// </summary>
    public string ProcessName { get; init; } = "文字起こし";
}

/// <summary>
/// 音声生成リクエスト情報の保持
/// </summary>
public record TtsGenerationRequest : IRetryableRequest
{
    /// <summary>
    /// 生成対象の音声キャッシュID
    /// </summary>
    public Guid AudioId { get; init; }

    /// <summary>
    /// 生成対象テキスト要素リストの取得または設定
    /// </summary>
    public List<TextItem> TextItems { get; set; } = [];

    /// <summary>
    /// 話者ボイス対応マップの取得または設定
    /// </summary>
    public Dictionary<Speaker, string> SpeakerVoiceMap { get; set; } = [];

    /// <summary>
    /// WAVファイル生成完了時の非同期コールバック
    /// </summary>
    public Func<Task>? OnWavCreatedAsync { get; set; }

    /// <summary>
    /// 進捗状況報告用非同期コールバックの取得または設定
    /// </summary>
    public Func<string, Task>? ReportProgressAction { get; set; }

    /// <summary>
    /// 実行中処理の名称の取得または設定
    /// </summary>
    public string ProcessName { get; init; } = "音声生成";

    /// <summary>
    /// 最終的な出力先ファイルパス
    /// </summary>
    public string DestinationFilePath { get; init; } = string.Empty;

    /// <summary>
    /// 指定モデル名の取得または設定
    /// </summary>
    public string? ModelName { get; set; }

    /// <summary>
    /// 指定AIプロバイダー種別の取得または設定
    /// </summary>
    public TtsProviderType? ProviderType { get; set; }

    /// <summary>
    /// 指定ボイス名の取得または設定
    /// </summary>
    public string VoiceName { get; set; } = string.Empty;
}