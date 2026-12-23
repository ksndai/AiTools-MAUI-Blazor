namespace AiTools.Services.Workflow;

/// <summary>
/// 外部で生成されたテキストまたはポッドキャスト対話を取り込んで保存し、設定に応じて音声生成を実行するワークフロー。
/// </summary>
public class ImportTextWithAudioWorkflow(
    ISettingsService settingsService,
    INetworkConditionService networkService,
    ILlmLoggingService llmLogging,
    ImportTextWithAudioArgs args)
    : TextWithAudioWorkflowBase(settingsService, networkService, args)
{
    public override string? ProcessName => $"{TaskTypeDisplayHelper.GetDisplayInfo(args.TargetTaskType).DisplayName}取り込み";
    public override bool IsSilent => true;

    public override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        await UpdateState(async s =>
        {
            switch (args.TargetTaskType)
            {
                case TaskType.Summary:
                    s.Summary = args.TextContent;
                    break;

                case TaskType.CommentAnalysis:
                    s.CommentAnalysis = args.TextContent;
                    break;

                case TaskType.Podcast:
                    s.PodcastDialogues = args.PodcastDialogues ?? [];
                    break;

                default:
                    throw new NotSupportedException($"未対応のタスク種別です: {args.TargetTaskType}");
            }
        }, saveImmediately: true);

        await llmLogging.LogExternalImportAsync(Key, args.TextContent ?? string.Empty);

        await TryExecuteAutoAudioAsync(args.TargetTaskType, cancellationToken);
    }
}