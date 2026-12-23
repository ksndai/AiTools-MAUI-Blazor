namespace AiTools.Services.Workflow;

/// <summary>
/// コンテンツの取得を行うワークフロー。
/// </summary>
public class ContentFetchWorkflow(
    ContentFetchArgs args
    ) : TypedWorkflowBase<IGenerationState>(args)
{
    public override string? ProcessName => args.State switch
    {
        YahooPageState => "ニュース取得",
        YouTubePageState => "YouTube動画情報取得",
        _ => "コンテンツ取得"
    };

    public override bool IsSilent => true;

    public override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var state = GetLatestState();

        switch (state)
        {
            case YahooPageState yahooState:
                await ExecuteChildWorkflowAsync<YahooNewsWorkflow>(
                    new YahooNewsWorkflowArgs(yahooState));
                break;

            case YouTubePageState youtubeState:
                await ExecuteChildWorkflowAsync<YouTubeFetchWorkflow>(
                    new YouTubeFetchArgs(youtubeState));
                break;

            default:
                throw new NotSupportedException($"未対応の状態型です: {state.GetType().Name}");
        }
    }
}