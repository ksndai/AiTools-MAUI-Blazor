namespace AiTools.Services.Workflow;

/// <summary>
/// 指定されたタスク種別のテキスト生成を実行し、設定が有効であれば続けて音声生成を実行するオーケストレーター。
/// </summary>
public class TextWithAudioWorkflow(
    ISettingsService settingsService,
    INetworkConditionService networkService,
    TextWithAudioArgs args)
    : TextWithAudioWorkflowBase(settingsService, networkService, args)
{
    public override string? ProcessName => TaskTypeDisplayHelper.GetDisplayInfo(args.TargetTaskType).DisplayName;
    public override bool IsSilent => true;

    public override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var state = GetLatestState();

        // コンテンツ未取得の場合は事前に取得
        if (!state.HasContentFetched)
        {
            var fetchArgs = new ContentFetchArgs(state);
            await ExecuteChildWorkflowAsync<ContentFetchWorkflow>(fetchArgs);
            state = GetLatestState();
        }

        // 対象タスク種別に応じたテキスト生成ワークフローの実行
        switch (args.TargetTaskType)
        {
            case TaskType.Summary:
                await ExecuteChildWorkflowAsync<SummaryWorkflow>(
                    new SummaryArgs(state, TaskType.Summary));
                break;

            case TaskType.CommentAnalysis:
                await ExecuteChildWorkflowAsync<CommentAnalysisWorkflow>(
                    new CommentAnalysisArgs(state, TaskType.CommentAnalysis));
                break;

            case TaskType.Podcast:
                await ExecuteChildWorkflowAsync<PodcastWorkflow>(
                    new PodcastArgs(state, TaskType.Podcast));
                break;

            default:
                throw new NotSupportedException($"未対応のタスク種別です: {args.TargetTaskType}");
        }

        await TryExecuteAutoAudioAsync(args.TargetTaskType, cancellationToken);
    }
}