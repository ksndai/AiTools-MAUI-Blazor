namespace AiTools.Core.Share.Models;

/// <summary>
/// 現在のアプリケーション設定を提供するインターフェース
/// </summary>
public interface IAppSettingsProvider
{
    /// <summary>
    /// 現在設定されているアプリケーション設定情報の取得処理
    /// </summary>
    AppSettings GetCurrentSettings();
}

/// <summary>
/// 選択可能なログレベルの管理と提供
/// </summary>
public static class SupportedLogLevels
{
    /// <summary>
    /// サポート対象となるすべてのログレベル情報のリスト
    /// </summary>
    public static readonly IReadOnlyList<SelectableOption<LogEventLevel>> All = new List<SelectableOption<LogEventLevel>>
    {
        new(LogEventLevel.Verbose, "Verbose (詳細)"),
        new(LogEventLevel.Debug, "Debug (デバッグ)"),
        new(LogEventLevel.Information, "Information (情報)"),
        new(LogEventLevel.Warning, "Warning (警告)"),
        new(LogEventLevel.Error, "Error (エラー)"),
        new(LogEventLevel.Fatal, "Fatal (致命的)")
    }.AsReadOnly();
}

/// <summary>
/// 各コンテンツタスクの再生設定
/// </summary>
public record ContentTaskSetting
{
    /// <summary>
    /// 対象のタスク種別
    /// </summary>
    public TaskType TaskType { get; set; }

    /// <summary>
    /// 音声のデフォルト再生速度
    /// </summary>
    [PlaybackRateRange]
    public double PlaybackRate { get; set; }
}

/// <summary>
/// SecureStorage キーと AppSettings 上の機密プロパティを対応付ける定義
/// </summary>
public readonly record struct SecretField(
    string Key,
    Func<AppSettings, string> Getter,
    Action<AppSettings, string> Setter);

/// <summary>
/// アプリケーション設定のルートデータ
/// </summary>
public record AppSettings : IValidatableObject
{
    /// <summary>
    /// 全機密プロパティの一元定義（保存・復元・エクスポート／インポート共通）
    /// </summary>
    public static readonly IReadOnlyList<SecretField> SecretFields = (SecretField[])
    [
        new(SecretKeys.GeminiApiKey, static s => s.Ai.GeminiApiKey, static (s, v) => s.Ai.GeminiApiKey = v),
        new(SecretKeys.OpenRouterApiKey, static s => s.Ai.OpenRouterApiKey, static (s, v) => s.Ai.OpenRouterApiKey = v),
        new(SecretKeys.YouTubeApiKey, static s => s.YouTube.ApiKey, static (s, v) => s.YouTube.ApiKey = v),
        new(SecretKeys.GoogleCloudApiKey, static s => s.Tts.GoogleCloudApiKey, static (s, v) => s.Tts.GoogleCloudApiKey = v)
    ];

    /// <summary>
    /// 各APIキーの履歴一覧（SecureStorageで管理、通常JSONシリアライズからは自動除外）
    /// </summary>
    [SecretProperty]
    public Dictionary<string, List<string>> SecretHistories { get; set; } = [];

    /// <summary>
    /// 指定されたキーに対応するAPIキー履歴リストを取得（未登録時は空リストを初期化して返却）
    /// </summary>
    public List<string> GetSecretHistory(string key)
    {
        if (!SecretHistories.TryGetValue(key, out var list))
        {
            list = [];
            SecretHistories[key] = list;
        }
        return list;
    }

    /// <summary>
    /// AIモデル関連の設定
    /// </summary>
    public AiSettings Ai { get; set; } = new();

    /// <summary>
    /// YouTube連携関連の設定
    /// </summary>
    public YouTubeSettings YouTube { get; set; } = new();

    /// <summary>
    /// Yahoo連携関連の設定
    /// </summary>
    public YahooSettings Yahoo { get; set; } = new();

    /// <summary>
    /// 音声合成関連の設定
    /// </summary>
    public TtsSettings Tts { get; set; } = new();

    /// <summary>
    /// コンテンツ生成パラメータの設定
    /// </summary>
    public GenerationSettings Generation { get; set; } = new();

    /// <summary>
    /// 画面表示およびユーザーインターフェースの設定
    /// </summary>
    public UiSettings Ui { get; set; } = new();

    /// <summary>
    /// 履歴管理関連の設定
    /// </summary>
    public HistorySettings History { get; set; } = new();

    /// <summary>
    /// ロギング動作の設定
    /// </summary>
    public LoggingSettings Logging { get; set; } = new();

    /// <summary>
    /// 各コンテンツタスクの統合設定
    /// </summary>
    public List<ContentTaskSetting> ContentTasks { get; set; } = CreateDefaultContentTasks();

    /// <summary>
    /// コンテンツタスクのデフォルト設定一覧を生成
    /// </summary>
    public static List<ContentTaskSetting> CreateDefaultContentTasks() =>
    [
        new() {
            TaskType = TaskType.Summary,
            PlaybackRate = 1.0
        },
        new() {
            TaskType = TaskType.CommentAnalysis,
            PlaybackRate = 1.0
        },
        new() {
            TaskType = TaskType.Podcast,
            PlaybackRate = 1.0
        }
    ];

    /// <summary>
    /// 設定全体の相関バリデーションチェック
    /// </summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var aiError = AiProviderValidator.GetValidationError(this);
        if (aiError is not null)
        {
            yield return new ValidationResult(aiError);
        }

        var ttsError = TtsProviderValidator.GetValidationError(this);
        if (ttsError is not null)
        {
            yield return new ValidationResult(ttsError);
        }

        var ytError = YouTubeValidator.GetMethodError(this);
        if (ytError is not null)
        {
            yield return new ValidationResult(ytError);
        }
    }
}

/// <summary>
/// AIプロバイダーおよびモデルの設定データ
/// </summary>
public record AiSettings
{
    [Display(Name = "メインAIプロバイダー")]
    [Required(ErrorMessage = ValidationMessages.NotSelectedFormat)]
    public AiProviderType SelectedProvider { get; set; } = AiProviderType.Gemini;

    [Display(Name = "思考レベル")]
    [Required(ErrorMessage = ValidationMessages.NotSelectedFormat)]
    public AiThinkingLevel ThinkingLevel { get; set; } = AiThinkingLevel.None;

    [Display(Name = "Gemini APIキー")]
    [SecretProperty]
    public string GeminiApiKey { get; set; } = "";

    [Display(Name = "Gemini テキスト生成モデル")]
    public string SelectedGeminiModel { get; set; } = "";

    [Display(Name = "Gemini 音声文字起こしモデル")]
    public string SelectedGeminiSttModel { get; set; } = "";

    [Display(Name = "Gemini 文字起こしモード")]
    [Required(ErrorMessage = ValidationMessages.NotSelectedFormat)]
    public GeminiTranscriptionMode GeminiTranscriptionMode { get; set; } = GeminiTranscriptionMode.Smart;

    [Display(Name = "OpenRouter APIキー")]
    [SecretProperty]
    public string OpenRouterApiKey { get; set; } = "";

    [Display(Name = "OpenRouter モデル")]
    public string SelectedOpenRouterModel { get; set; } = "";

    /// <summary>
    /// 指定されたプロバイダーのデフォルトモデルIDの取得
    /// </summary>
    public string GetDefaultModel(AiProviderType providerType) => providerType switch
    {
        AiProviderType.Gemini => SelectedGeminiModel,
        AiProviderType.OpenRouter => SelectedOpenRouterModel,
        _ => throw new ArgumentOutOfRangeException(nameof(providerType), providerType, "未対応のAIプロバイダーです。")
    };
}

/// <summary>
/// YouTubeデータ取得および処理の設定データ
/// </summary>
public record YouTubeSettings
{
    [Display(Name = "YouTube APIキー")]
    [SecretProperty]
    [Required(ErrorMessage = ValidationMessages.NotEnteredFormat)]
    public string ApiKey { get; set; } = "";

    [Display(Name = "情報の取得方法")]
    [Required(ErrorMessage = ValidationMessages.NotSelectedFormat)]
    public YouTubeInputMethod InputMethod { get; set; } = YouTubeInputMethod.GeminiApi;

    [Display(Name = "コメント並び順")]
    [Required(ErrorMessage = ValidationMessages.NotSelectedFormat)]
    public YouTubeCommentOrderType CommentOrder { get; set; } = YouTubeCommentOrderType.Relevance;
}

/// <summary>
/// Yahooニュース連携の設定データ
/// </summary>
public record YahooSettings
{
    [Display(Name = "コメント並び順")]
    [Required(ErrorMessage = ValidationMessages.NotSelectedFormat)]
    public YahooCommentOrderType CommentOrder { get; set; } = YahooCommentOrderType.Recommended;
}

/// <summary>
/// 音声合成サービスおよび話者の設定データ
/// </summary>
public record TtsSettings
{
    [Display(Name = "メインボイス用プロバイダー")]
    [Required(ErrorMessage = ValidationMessages.NotSelectedFormat)]
    public TtsProviderType SelectedMainProvider { get; set; } = TtsProviderType.GoogleCloud;

    [Display(Name = "対話用ボイス用プロバイダー")]
    [Required(ErrorMessage = ValidationMessages.NotSelectedFormat)]
    public TtsProviderType SelectedDialogueProvider { get; set; } = TtsProviderType.Gemini;

    [Display(Name = "Google Cloud APIキー")]
    [SecretProperty]
    public string GoogleCloudApiKey { get; set; } = "";

    [Display(Name = "Google Cloud メインボイス")]
    public string SelectedGoogleCloudMainVoice { get; set; } = "";

    [Display(Name = "Google Cloud 女性ボイス")]
    public string SelectedGoogleCloudFemaleVoice { get; set; } = "";

    [Display(Name = "Google Cloud 男性ボイス")]
    public string SelectedGoogleCloudMaleVoice { get; set; } = "";

    [Display(Name = "Gemini TTS モデル")]
    public string SelectedGeminiModel { get; set; } = "";

    [Display(Name = "Gemini メインボイス")]
    public string SelectedGeminiMainVoice { get; set; } = "";

    [Display(Name = "Gemini 女性ボイス")]
    public string SelectedGeminiFemaleVoice { get; set; } = "";

    [Display(Name = "Gemini 男性ボイス")]
    public string SelectedGeminiMaleVoice { get; set; } = "";
}

/// <summary>
/// AI生成処理における制限値および出力有無の設定データ
/// </summary>
public record GenerationSettings
{
    [Display(Name = "生成完了後に音声を自動作成")]
    public bool AutoGenerateAudio { get; set; } = false;

    [Display(Name = "モバイル通信時は音声自動作成を無効化")]
    public bool SkipAutoAudioOnMobile { get; set; } = true;

    [Display(Name = "コメント取得・使用上限数")]
    [Range(SettingsConstants.MinimumRequiredCommentCount, 100, ErrorMessage = ValidationMessages.RangeFormat)]
    public int MaxCommentCount { get; set; } = 30;

    [Display(Name = "使用コメント最大文字数")]
    [MaxCommentsLen]
    public int MaxCommentLengthToAnalyze { get; set; } = 500;

    [Display(Name = "リトライ回数")]
    [Range(0, 10, ErrorMessage = ValidationMessages.RangeFormat)]
    public int RetryCount { get; set; } = 2;

    [Display(Name = "リトライ初回待機時間")]
    [Range(1, 120, ErrorMessage = ValidationMessages.RangeSecondsFormat)]
    public int RetryDelaySeconds { get; set; } = 30;
}

/// <summary>
/// ユーザーインターフェース表示スタイルの設定データ
/// </summary>
public record UiSettings
{
    [Display(Name = "実行ログを初期状態で最小化")]
    public bool IsWorkflowMessageMinimized { get; set; } = false;
}

/// <summary>
/// 履歴管理関連の設定データ
/// </summary>
public record HistorySettings
{
    [Display(Name = "古い履歴の自動削除")]
    [Required(ErrorMessage = ValidationMessages.NotSelectedFormat)]
    public HistoryRetentionPeriod RetentionPeriod { get; set; } = HistoryRetentionPeriod.None;
}

/// <summary>
/// ロギング関連の設定データ
/// </summary>
public record LoggingSettings
{
    [Display(Name = "ログレベル")]
    [Required(ErrorMessage = ValidationMessages.NotSelectedFormat)]
    public LogEventLevel MinimumLevel { get; set; } =
#if DEBUG
        LogEventLevel.Debug;
#else
        LogEventLevel.Information;
#endif
}
