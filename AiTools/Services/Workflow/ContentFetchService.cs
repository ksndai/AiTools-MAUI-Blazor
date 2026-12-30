namespace AiTools.Services.Workflow;

public class ContentFetchService(
    IYahooNewsService yahooNewsService,
    IYouTubeApiClient youTubeApiClient,
    IYouTubeExplodeService youtubeService,
    ISttGenerationService sttGenerationService)
{
    public static string GetProcessName(GenerationStateBase state) => state switch
    {
        YahooPageState => "ニュース取得",
        YouTubePageState => "YouTube動画情報取得",
        _ => throw new NotSupportedException($"未対応の状態型です: {state.GetType().Name}")
    };

    public Task FetchAsync(
        GenerationStateBase state,
        WorkflowContext context,
        Func<Task> saveAsync,
        CancellationToken cancellationToken) => state switch
    {
        YahooPageState yahoo => FetchYahooAsync(yahoo, context, saveAsync, cancellationToken),
        YouTubePageState youtube => FetchYouTubeAsync(youtube, context, saveAsync, cancellationToken),
        _ => throw new NotSupportedException($"未対応の状態型です: {state.GetType().Name}")
    };

    private async Task FetchYahooAsync(
        YahooPageState state,
        WorkflowContext context,
        Func<Task> saveAsync,
        CancellationToken cancellationToken)
    {
        await context.EnterStepAsync(TaskType.GetContent, GetProcessName(state));

        var content = await yahooNewsService.FetchNewsContentAsync(
            state.Url,
            state.CommentOrder,
            context.ReportProgressAsync,
            onUpdate: async updatedContent =>
            {
                state.NewsContent = updatedContent;
                await saveAsync();
            },
            cancellationToken);

        state.NewsContent = content;
        await saveAsync();
    }

    private async Task FetchYouTubeAsync(
        YouTubePageState state,
        WorkflowContext context,
        Func<Task> saveAsync,
        CancellationToken cancellationToken)
    {
        await context.EnterStepAsync(TaskType.GetContent, GetProcessName(state));

        state.VideoInfo = await youTubeApiClient.GetYouTubeVideoInfoAsync(state.VideoId, state.CommentOrder, cancellationToken);
        await saveAsync();

        switch (state.InputMethod)
        {
            case YouTubeInputMethod.AudioAndStt:
                await DownloadAndTranscribeAsync(state, context, saveAsync, cancellationToken);
                break;

            case YouTubeInputMethod.Subtitle:
                await FetchYouTubeSubtitleAsync(state, context, saveAsync, cancellationToken);
                break;
        }
    }

    private async Task DownloadAndTranscribeAsync(
        YouTubePageState state,
        WorkflowContext context,
        Func<Task> saveAsync,
        CancellationToken cancellationToken)
    {
        await context.EnterStepAsync(TaskType.GetContent, "YouTube音声データ取得");

        var (audioStream, streamInfo) = await youtubeService.GetAudioStreamWithInfoAsync(state.VideoId, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        string tempFilePath = Path.Combine(
            FileSystem.CacheDirectory,
            $"yt_stt_{Guid.NewGuid()}.{streamInfo.Container.Name}");

        try
        {
            long fileSize;
            await using (audioStream)
            await using (var fileStream = FileStreamFactory.CreateAsyncWriter(tempFilePath))
            {
                await audioStream.CopyToAsync(fileStream, cancellationToken);
                await fileStream.FlushAsync(cancellationToken);
                fileSize = fileStream.Length;
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (fileSize == 0)
            {
                throw new InvalidOperationException("ダウンロードした音声データが空でした。");
            }

            AppLog.Debug($"YouTube音声ダウンロード完了: {state.VideoId} ({streamInfo.Container.Name}, {fileSize:N0} bytes)");

            const string processName = "文字起こし";
            await context.EnterStepAsync(TaskType.GetContent, processName);

            var sttRequest = new SttGenerationRequest
            {
                FilePath = tempFilePath,
                TranscriptionMode = state.GeminiTranscriptionMode,
                MimeType = $"audio/{streamInfo.Container.Name}",
                ProcessName = processName,
                ReportProgressAction = context.ReportProgressAsync
            };

            state.Transcript = await sttGenerationService.TranscribeAsync(sttRequest, cancellationToken);
            await saveAsync();

            AppLog.Debug($"文字起こし完了: {state.Transcript.Length}文字");
        }
        finally
        {
            FileHelper.DeleteFileSafe(tempFilePath);
        }
    }

    private async Task FetchYouTubeSubtitleAsync(
        YouTubePageState state,
        WorkflowContext context,
        Func<Task> saveAsync,
        CancellationToken cancellationToken)
    {
        await context.EnterStepAsync(TaskType.GetContent, "YouTube字幕取得");

        state.Transcript = await youtubeService.GetVideoCaptionsAsync(state.VideoId, cancellationToken);
        await saveAsync();
    }
}
