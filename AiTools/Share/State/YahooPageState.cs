namespace AiTools.Share.State;

/// <summary>
/// Yahoo!ニュース記事の状態管理クラス
/// </summary>
public class YahooPageState : GenerationStateBase
{
    public override AppPage Page => AppPage.Yahoo;
    public override string? Title => NewsContent.Title;
    public override string Content => NewsContent.Content;
    public override bool HasContentFetched =>
        !string.IsNullOrWhiteSpace(NewsContent.Title) && !string.IsNullOrWhiteSpace(NewsContent.Content);

    public YahooCommentOrderType CommentOrder { get; set; }
    public NewsContent NewsContent { get; set; } = new();

    public override List<CommentData>? Comments => NewsContent.Comments;
    public override DateTime? ContentPublishedAt => NewsContent.PublishedAt;
    public override string? Source => "Yahooニュース";
    public override PromptContent? PromptContent => new(Content, "記事本文");

    public override void SetComments(List<CommentData> comments) => NewsContent.Comments = comments;

    public override void ApplySettings(AppSettings settings)
    {
        CommentOrder = settings.Yahoo.CommentOrder;
    }

    public override string? GenerateNormalizedUrl() => YahooNewsUrlValidator.GetValidUrl(Url);

    protected override void CopyCustomSettingsFrom(GenerationStateBase source)
    {
        if (source is YahooPageState yp)
        {
            CommentOrder = yp.CommentOrder;
        }
    }

    protected override void MapCustomPropertiesToEntity(History history)
    {
        history.YahooCommentOrder = CommentOrder;
    }

    protected override void RestoreArchivedContent(History history)
    {
        NewsContent = new()
        {
            Title = history.Title,
            Content = history.Content,
            Comments = ConvertEntitiesToCommentData(history.Comments),
            PublishedAt = history.ContentPublishedAt
        };
        CommentOrder = history.YahooCommentOrder.GetValueOrDefault();
    }
}
