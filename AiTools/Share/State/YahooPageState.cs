namespace AiTools.Share.State;

/// <summary>
/// Yahoo!ニュース記事の状態管理クラス
/// </summary>
public class YahooPageState : IGenerationState
{
    /// <summary>
    /// 履歴の一意識別子
    /// </summary>
    public Guid HistoryId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// ページ種別
    /// </summary>
    public AppPage Page => AppPage.Yahoo;

    /// <summary>
    /// 対象記事のURL
    /// </summary>
    public string Url { get; set; } = "";

    /// <summary>
    /// 記事タイトル
    /// </summary>
    public string? Title => NewsContent.Title;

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
    /// コメント並び順設定
    /// </summary>
    public YahooCommentOrderType CommentOrder { get; set; }

    /// <summary>
    /// 取得したニュースの構造化データ
    /// </summary>
    public NewsContent NewsContent { get; set; } = new();

    /// <summary>
    /// ニュース本文
    /// </summary>
    public string Content => NewsContent.Content;

    /// <summary>
    /// コンテンツ情報が取得済みかどうか
    /// </summary>
    public bool HasContentFetched =>
        !string.IsNullOrWhiteSpace(NewsContent.Title) && !string.IsNullOrWhiteSpace(NewsContent.Content);

    /// <summary>
    /// コメント一覧
    /// </summary>
    public List<CommentData>? Comments => NewsContent.Comments;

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
    /// コンテンツ公開日時
    /// </summary>
    DateTime? IPromptContext.ContentPublishedAt => NewsContent.PublishedAt;

    /// <summary>
    /// 情報ソース名
    /// </summary>
    string? IPromptContext.Source => "Yahooニュース";

    /// <summary>
    /// プロンプト用コンテンツ
    /// </summary>
    PromptContent? IPromptContext.PromptContent => new(Content, "記事本文");

    /// <summary>
    /// URLの正規化および検証
    /// </summary>
    string? IGenerationState.GenerateNormalizedUrl() => YahooNewsUrlValidator.GetValidUrl(Url);

    /// <summary>
    /// コメント情報の更新
    /// </summary>
    void IGenerationState.SetComments(List<CommentData> comments) => NewsContent.Comments = comments;

    /// <summary>
    /// 固有の設定反映
    /// </summary>
    void IGenerationState.SetCustomGenerationSettings(AppSettings settings)
    {
        CommentOrder = settings.Yahoo.CommentOrder;
    }

    /// <summary>
    /// 固有設定のコピー
    /// </summary>
    void IGenerationState.CopyCustomSettingsFrom(IGenerationState source)
    {
        if (source is YahooPageState yp)
        {
            CommentOrder = yp.CommentOrder;
        }
    }

    /// <summary>
    /// 履歴エンティティへの固有プロパティのマッピング
    /// </summary>
    History IGenerationState.MapCustomPropertiesToEntity(History history)
    {
        history.YahooCommentOrder = CommentOrder;
        return history;
    }

    /// <summary>
    /// 履歴データからのコンテンツ復元
    /// </summary>
    void IGenerationState.RestoreArchivedContent(History history)
    {
        var comments = GenerationStateExtensions.ConvertEntitiesToCommentData(history.Comments);
        NewsContent = new()
        {
            Title = history.Title,
            Content = history.Content,
            Comments = comments,
            PublishedAt = history.ContentPublishedAt
        };
        CommentOrder = history.YahooCommentOrder.GetValueOrDefault();
    }
}