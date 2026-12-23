namespace AiTools.Services.Workflow;

public class YahooNewsWorkflow(
    IYahooNewsService yahooNewsService,
    YahooNewsWorkflowArgs args,
    ILogger<YahooNewsWorkflow> logger)
    : TypedWorkflowBase<YahooPageState>(args)
{
    public override string ProcessName => "ニュース取得";

    public override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var state = GetLatestState();

        // スクレイピング実行
        var content = await yahooNewsService.FetchNewsContentAsync(
            state.Url,
            state.CommentOrder,
            ReportProgress,
            onUpdate: async (updatedContent) =>
            {
                await UpdateState(async s =>
                {
                    s.NewsContent = updatedContent;
                }, saveImmediately: false);
            },
            cancellationToken);

        await UpdateState(async s =>
        {
            s.NewsContent = content;
        }, saveImmediately: true);

        logger.LogDebug("ニュース取得完了: {Title}", content.Title);
    }
}