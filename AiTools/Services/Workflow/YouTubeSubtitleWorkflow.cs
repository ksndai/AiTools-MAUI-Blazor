namespace AiTools.Services.Workflow;

/// <summary>
/// YouTubeから字幕データを取得するワークフロー。
/// </summary>
public class YouTubeSubtitleWorkflow(
    IYouTubeExplodeService youtubeService,
    YouTubeSubtitleWorkflowArgs args,
    ILogger<YouTubeSubtitleWorkflow> logger)
    : TypedWorkflowBase<YouTubePageState>(args)
{
    public override string ProcessName => "YouTube字幕取得";

    public override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        // 字幕リストを取得
        var caption = await youtubeService.GetVideoCaptionsAsync(args.VideoId, cancellationToken);

        await UpdateState(async s =>
        {
            s.ContentToUpload = new SubtitleContent(caption);
        }, saveImmediately: true);

        logger.LogDebug("字幕取得完了: {caption}", caption);
    }
}