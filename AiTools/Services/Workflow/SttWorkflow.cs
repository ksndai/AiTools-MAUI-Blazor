namespace AiTools.Services.Workflow;

/// <summary>
/// 動画の音声をダウンロードし、それをテキストに変換するワークフロー。
/// </summary>
public class SttWorkflow(
    ISttGenerationService sttGenerationService,
    SttWorkflowArgs args,
    ILogger<SttWorkflow> logger)
    : TypedWorkflowBase<YouTubePageState>(args)
{
    public override string ProcessName => "文字起こし";

    public override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var state = GetLatestState();
        var audioArgs = new YouTubeAudioWorkflowArgs(args.VideoId, state, args.TaskType);

        await ExecuteChildWorkflowAsync<YouTubeAudioWorkflow>(audioArgs);
        state = GetLatestState();

        await ReportProgress(string.Empty);

        if (state.ContentToUpload is AudioContent audioContent)
        {
            var sttRequest = new SttGenerationRequest
            {
                FilePath = audioContent.FilePath,
                TranscriptionMode = state.GeminiTranscriptionMode,
                MimeType = audioContent.MimeType,
                ProcessName = ProcessName,
                ReportProgressAction = ReportProgress
            };

            var transcript = await sttGenerationService.TranscribeAsync(sttRequest, cancellationToken);

            await UpdateState(async s =>
            {
                s.ContentToUpload = new SubtitleContent(transcript);
            }, saveImmediately: true);

            logger.LogDebug("文字起こし完了: {transcript}", transcript);
        }
        else
        {
            logger.LogError("音声データが見つかりません。");
            throw new InvalidOperationException("文字起こしに必要な音声データが見つかりませんでした。");
        }
    }
}