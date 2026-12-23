namespace AiTools.Services.Workflow;

public class YouTubeAudioWorkflow(
    IYouTubeExplodeService youtubeService,
    IAudioFileManager audioFileManager,
    YouTubeAudioWorkflowArgs args,
    ILogger<YouTubeAudioWorkflow> logger)
    : TypedWorkflowBase<YouTubePageState>(args)
{
    public override string ProcessName => "YouTube音声データ取得";

    public override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var (audioStream, streamInfo) = await youtubeService.GetAudioStreamWithInfoAsync(args.VideoId, cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        var dir = AudioPathHelper.GetYouTubeAudioTempDirectory();
        if (!Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        string tempFilePath = AudioPathHelper.GetYouTubeAudioTempPath(Key.Id);
        string finalFilePath = AudioPathHelper.GetYouTubeAudioPath(Key.Id, streamInfo.Container.Name);
        long fileSize;

        try
        {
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

            audioFileManager.DeleteYouTubeAudioFiles(Key.Id);
            File.Move(tempFilePath, finalFilePath, overwrite: true);
        }
        finally
        {
            FileHelper.DeleteFileSafe(tempFilePath);
        }

        var mimeType = $"audio/{streamInfo.Container.Name}";

        await UpdateState(async s =>
        {
            s.ContentToUpload = new AudioContent(finalFilePath, mimeType);
        });

        logger.LogDebug("音声ダウンロード完了: {Size} bytes, Path: {Path}", fileSize, finalFilePath);
    }
}