namespace AiTools.Share.State;

/// <summary>
/// YouTube動画の状態管理クラス
/// </summary>
public class YouTubePageState : GenerationStateBase
{
    public override AppPage Page => AppPage.YouTube;
    public override string? Title => VideoInfo.Title;
    public string VideoId => YouTubeUrlParser.GetVideoInfo(Url)?.VideoId ?? "";
    public override string Content => VideoInfo.Description;

    public YouTubeInputMethod InputMethod { get; set; }
    public YouTubeCommentOrderType CommentOrder { get; set; }
    public GeminiTranscriptionMode GeminiTranscriptionMode { get; set; }
    public YouTubeVideoDetail VideoInfo { get; set; } = new();

    public override bool HasContentFetched =>
        !string.IsNullOrWhiteSpace(VideoInfo.Title) &&
        InputMethod switch
        {
            YouTubeInputMethod.GeminiApi => !string.IsNullOrWhiteSpace(Url),
            YouTubeInputMethod.Subtitle or YouTubeInputMethod.AudioAndStt => !string.IsNullOrEmpty(Transcript),
            _ => false
        };

    public override string? VideoUrl =>
        InputMethod == YouTubeInputMethod.GeminiApi && HasContentFetched ? Url : null;

    public override List<CommentData>? Comments => VideoInfo.Comments;
    public override DateTime? ContentPublishedAt => VideoInfo.PublishedAt;
    public override string? YouTubeChannelName => VideoInfo.ChannelName;
    public override string? Source => "YouTube";
    public override PromptContent? PromptContent =>
        string.IsNullOrWhiteSpace(Transcript) ? null : new(Transcript, "字幕・文字起こし");

    public override void OnProviderChanged(AiProviderType newProvider)
    {
        InputMethod = YouTubeValidator.GetValidInputMethod(InputMethod, newProvider);
    }

    public override void SetComments(List<CommentData> comments) => VideoInfo.Comments = comments;

    public override void ApplySettings(AppSettings settings)
    {
        InputMethod = settings.YouTube.InputMethod;
        CommentOrder = settings.YouTube.CommentOrder;
        GeminiTranscriptionMode = settings.Ai.GeminiTranscriptionMode;
    }

    public override string? GenerateNormalizedUrl() =>
        YouTubeUrlParser.GetVideoInfo(Url)?.NormalizedUrl;

    protected override string? ValidateCustomExecutionSettings() =>
        YouTubeValidator.GetValidationError(InputMethod, ProviderType);

    protected override void CopyCustomSettingsFrom(GenerationStateBase source)
    {
        if (source is YouTubePageState yt)
        {
            InputMethod = yt.InputMethod;
            CommentOrder = yt.CommentOrder;
            GeminiTranscriptionMode = yt.GeminiTranscriptionMode;
        }
    }

    protected override void MapCustomPropertiesToEntity(History history)
    {
        history.YouTubeInputMethod = InputMethod;
        history.YouTubeCommentOrder = CommentOrder;
        history.YouTubeChannelName = VideoInfo.ChannelName;
        history.GeminiTranscriptionMode = GeminiTranscriptionMode;
    }

    protected override void RestoreArchivedContent(History history)
    {
        VideoInfo = new()
        {
            Comments = ConvertEntitiesToCommentData(history.Comments),
            Title = history.Title,
            Description = history.Content,
            PublishedAt = history.ContentPublishedAt,
            ChannelName = history.YouTubeChannelName
        };

        InputMethod = history.YouTubeInputMethod.GetValueOrDefault();
        CommentOrder = history.YouTubeCommentOrder.GetValueOrDefault();
        GeminiTranscriptionMode = history.GeminiTranscriptionMode.GetValueOrDefault();
    }
}
