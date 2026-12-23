namespace AiTools.Share.State;

/// <summary>
/// YouTube動画の状態管理クラス
/// </summary>
public class YouTubePageState : IGenerationState
{
    /// <summary>
    /// 履歴の一意識別子
    /// </summary>
    public Guid HistoryId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// ページ種別
    /// </summary>
    public AppPage Page => AppPage.YouTube;

    /// <summary>
    /// 対象動画のURL
    /// </summary>
    public string Url { get; set; } = "";

    /// <summary>
    /// 動画タイトル
    /// </summary>
    public string? Title => VideoInfo.Title;

    /// <summary>
    /// 動画ID
    /// </summary>
    public string VideoId => YouTubeUrlParser.GetVideoInfo(Url)?.VideoId ?? "";

    /// <summary>
    /// AIプロバイダー種別
    /// </summary>
    public AiProviderType ProviderType { get; set; }

    /// <summary>
    /// 選択中のAIモデル名
    /// </summary>
    public string SelectedModel { get; set; } = string.Empty;

    /// <summary>
    /// 音声キャッシュの識別子辞書
    /// </summary>
    public Dictionary<TaskType, Guid> AudioCacheIds { get; set; } = [];

    /// <summary>
    /// YouTube専用の入力方法設定
    /// </summary>
    public YouTubeInputMethod InputMethod { get; set; }

    /// <summary>
    /// コメント並び順設定
    /// </summary>
    public YouTubeCommentOrderType CommentOrder { get; set; }

    /// <summary>
    /// Gemini文字起こしモード設定
    /// </summary>
    public GeminiTranscriptionMode GeminiTranscriptionMode { get; set; }

    /// <summary>
    /// 動画詳細情報
    /// </summary>
    public YouTubeVideoDetail VideoInfo { get; set; } = new();

    /// <summary>
    /// 動画の概要欄テキスト
    /// </summary>
    public string Content => VideoInfo.Description;

    /// <summary>
    /// コンテンツ情報が取得済みかどうか
    /// </summary>
    public bool HasContentFetched =>
        !string.IsNullOrWhiteSpace(VideoInfo.Title) &&
        InputMethod switch
        {
            YouTubeInputMethod.Subtitle => ContentToUpload is SubtitleContent,
            YouTubeInputMethod.AudioAndStt => ContentToUpload is SubtitleContent,
            YouTubeInputMethod.Audio => ContentToUpload is AudioContent,
            YouTubeInputMethod.GeminiApi => ContentToUpload is YouTubeUrlContent,
            _ => false
        };

    /// <summary>
    /// アップロード対象コンテンツ（音声・字幕・URL等）
    /// </summary>
    public UploadedContent? ContentToUpload { get; set; }

    /// <summary>
    /// 字幕テキスト
    /// </summary>
    public string? Transcript =>
        ContentToUpload is SubtitleContent subtitleContent
            ? subtitleContent.Subtitles
            : null;

    /// <summary>
    /// AI要約内容
    /// </summary>
    public string? Summary { get; set; }

    /// <summary>
    /// コメント分析結果
    /// </summary>
    public string? CommentAnalysis { get; set; }

    /// <summary>
    /// ポッドキャスト対話リスト
    /// </summary>
    public List<DialogueEntry> PodcastDialogues { get; set; } = [];

    /// <summary>
    /// AIプロバイダー変更時の入力方式自動補正
    /// </summary>
    void IAiSelectorState.OnProviderChanged(AiProviderType newProvider)
    {
        InputMethod = YouTubeValidator.GetValidInputMethod(
            InputMethod,
            newProvider);
    }

    /// <summary>
    /// コメント一覧
    /// </summary>
    List<CommentData>? IPromptContext.Comments => VideoInfo.Comments;

    /// <summary>
    /// 公開日時
    /// </summary>
    DateTime? IPromptContext.ContentPublishedAt => VideoInfo.PublishedAt;

    /// <summary>
    /// チャンネル名
    /// </summary>
    string? IPromptContext.YouTubeChannelName => VideoInfo.ChannelName;

    /// <summary>
    /// 情報ソース名
    /// </summary>
    string? IPromptContext.Source => "YouTube";

    /// <summary>
    /// プロンプト用コンテンツ
    /// </summary>
    PromptContent? IPromptContext.PromptContent =>
        string.IsNullOrWhiteSpace(Transcript) ? null : new(Transcript, "字幕・文字起こし");

    /// <summary>
    /// URLの正規化処理
    /// </summary>
    string? IGenerationState.GenerateNormalizedUrl() =>
        YouTubeUrlParser.GetVideoInfo(Url)?.NormalizedUrl;

    /// <summary>
    /// 固有の実行前検証処理
    /// </summary>
    string? IGenerationState.ValidateCustomExecutionSettings()
    {
        return YouTubeValidator.GetValidationError(
            InputMethod,
            ProviderType);
    }

    /// <summary>
    /// コメント情報の更新
    /// </summary>
    void IGenerationState.SetComments(List<CommentData> comments) => VideoInfo.Comments = comments;

    /// <summary>
    /// 固有の設定反映
    /// </summary>
    void IGenerationState.SetCustomGenerationSettings(AppSettings settings)
    {
        InputMethod = settings.YouTube.InputMethod;
        CommentOrder = settings.YouTube.CommentOrder;
        GeminiTranscriptionMode = settings.Ai.GeminiTranscriptionMode;
    }

    /// <summary>
    /// 固有設定のコピー
    /// </summary>
    void IGenerationState.CopyCustomSettingsFrom(IGenerationState source)
    {
        if (source is YouTubePageState yt)
        {
            InputMethod = yt.InputMethod;
            CommentOrder = yt.CommentOrder;
            GeminiTranscriptionMode = yt.GeminiTranscriptionMode;
        }
    }

    /// <summary>
    /// 履歴エンティティへの固有プロパティのマッピング
    /// </summary>
    History IGenerationState.MapCustomPropertiesToEntity(History history)
    {
        history.YouTubeInputMethod = InputMethod;
        history.YouTubeCommentOrder = CommentOrder;
        history.YouTubeChannelName = VideoInfo.ChannelName;
        history.GeminiTranscriptionMode = GeminiTranscriptionMode;
        return history;
    }

    /// <summary>
    /// 履歴データからのコンテンツ復元
    /// </summary>
    void IGenerationState.RestoreArchivedContent(History history)
    {
        var comments = GenerationStateExtensions.ConvertEntitiesToCommentData(history.Comments);

        VideoInfo = new()
        {
            Comments = comments,
            Title = history.Title,
            Description = history.Content,
            PublishedAt = history.ContentPublishedAt,
            ChannelName = history.YouTubeChannelName
        };

        InputMethod = history.YouTubeInputMethod.GetValueOrDefault();
        CommentOrder = history.YouTubeCommentOrder.GetValueOrDefault();
        GeminiTranscriptionMode = history.GeminiTranscriptionMode.GetValueOrDefault();

        if (InputMethod == YouTubeInputMethod.GeminiApi &&
            !string.IsNullOrWhiteSpace(history.Title) &&
            !string.IsNullOrWhiteSpace(history.OriginalUrl))
        {
            ContentToUpload = new YouTubeUrlContent(history.OriginalUrl);
        }
        else if (InputMethod == YouTubeInputMethod.Audio &&
                 !string.IsNullOrWhiteSpace(history.Title) &&
                 AudioPathHelper.FindYouTubeAudio(history.Id) is { } cachedAudio)
        {
            ContentToUpload = new AudioContent(cachedAudio.FilePath, cachedAudio.MimeType);
        }
        else if (!string.IsNullOrEmpty(history.Transcript))
        {
            ContentToUpload = new SubtitleContent(history.Transcript);
        }
    }
}