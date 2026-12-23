namespace AiTools.Services.Workflow;

/// <summary>
/// 音声生成および永続化プロセスの制御
/// </summary>
public class AudioWorkflow(
    ITtsGenerationService ttsService,
    IAudioFileManager audioFileManager,
    AudioArgs args,
    ILogger<AudioWorkflow> logger)
    : TypedWorkflowBase<IAudioState>(args)
{
    /// <summary>
    /// プロセス名
    /// </summary>
    public override string? ProcessName => args.ProcessName;

    /// <summary>
    /// 音声生成ワークフローの実行処理
    /// </summary>
    public override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var audioId = Guid.NewGuid();

        // 最終的な本番ファイルパス
        string finalFilePath = AudioPathHelper.GetOpusPath(audioId);

        var generationRequest = new TtsGenerationRequest()
        {
            AudioId = audioId,
            TextItems = args.TextItems,
            ProcessName = args.ProcessName,
            ReportProgressAction = ReportProgress,
            DestinationFilePath = finalFilePath,
            OnWavCreatedAsync = async () =>
            {
                // 音声キャッシュテーブルに追加
                await audioFileManager.RegisterAudioAsync(audioId);

                // 状態の更新と音声参照テーブルに追加
                await UpdateState(async s =>
                {
                    s.AudioCacheIds[Key.TaskType] = audioId;
                }, saveImmediately: true);
            }
        };

        await ttsService.GenerateAudioAsync(generationRequest, cancellationToken);

        // 処理完了ログ出力
        logger.LogDebug("{ProcessName}完了: {Id}, AudioId: {AudioId}", ProcessName, Key.Id, audioId);
    }
}