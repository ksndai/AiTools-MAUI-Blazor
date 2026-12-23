namespace AiTools.Services.Workflow;

public class YouTubeFetchWorkflow(
    IYouTubeAppService youTubeAppService,
    YouTubeFetchArgs args)
    : TypedWorkflowBase<YouTubePageState>(args)
{
    public override string ProcessName => "YouTube動画情報取得";

    public override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var state = GetLatestState();

        // 動画の基本情報を取得
        var videoInfo = await youTubeAppService.GetYouTubeVideoInfoAsync(state.VideoId, state.CommentOrder, cancellationToken);

        await UpdateState(async s =>
        {
            s.VideoInfo = videoInfo;
        }, saveImmediately: true);

        // 入力方法に応じた子ワークフローの実行
        switch (state.InputMethod)
        {
            case YouTubeInputMethod.AudioAndStt:
                await ExecuteChildWorkflowAsync<SttWorkflow>(
                    new SttWorkflowArgs(state.VideoId, state, TaskType.GetContent));
                break;

            case YouTubeInputMethod.Audio:
                await ExecuteChildWorkflowAsync<YouTubeAudioWorkflow>(
                    new YouTubeAudioWorkflowArgs(state.VideoId, state, TaskType.GetContent));
                break;

            case YouTubeInputMethod.Subtitle:
                await ExecuteChildWorkflowAsync<YouTubeSubtitleWorkflow>(
                    new YouTubeSubtitleWorkflowArgs(state.VideoId, state, TaskType.GetContent));
                break;

            case YouTubeInputMethod.GeminiApi:
                await UpdateState(async s =>
                {
                    s.ContentToUpload = new YouTubeUrlContent(state.Url);
                });
                break;
        }
    }
}