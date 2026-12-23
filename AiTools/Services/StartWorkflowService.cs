namespace AiTools.Services;

/// <summary>
/// 業務目的に応じた各種ワークフローの開始処理を制御するインターフェース
/// </summary>
public interface IStartWorkflowService
{
    /// <summary>
    /// 指定されたタスク種別に応じたワークフローの開始
    /// </summary>
    void Start(TaskType taskType, IAudioState state);

    /// <summary>
    /// 外部生成テキストの取り込みワークフローの開始
    /// </summary>
    void StartImport(
        TaskType taskType,
        IGenerationState state,
        string? textContent = null,
        List<DialogueEntry>? podcastDialogues = null);
}

/// <summary>
/// ワークフローの実行準備および開始処理の実装クラス
/// </summary>
public class StartWorkflowService(IWorkflowManagerService workflowManagerService) : IStartWorkflowService
{
    /// <summary>
    /// 指定されたタスク種別に応じたワークフローの開始
    /// </summary>
    public void Start(TaskType taskType, IAudioState state)
    {
        _ = (taskType, state) switch
        {
            (TaskType.GetContent, IGenerationState gen) =>
                workflowManagerService.ExecuteWorkflowAsync<ContentFetchWorkflow>(
                    new ContentFetchArgs(gen)),

            (TaskType.Summary or TaskType.CommentAnalysis or TaskType.Podcast, IGenerationState gen) =>
                workflowManagerService.ExecuteWorkflowAsync<TextWithAudioWorkflow>(
                    new TextWithAudioArgs(taskType, gen)),

            (TaskType.SummaryAudio or TaskType.CommentAnalysisAudio or TaskType.PodcastAudio, IGenerationState gen) =>
                workflowManagerService.ExecuteWorkflowAsync<AudioWorkflow>(gen.GetAudioArgs(taskType)),

            (TaskType.SpeechAudio, SpeechPageState speech) =>
                workflowManagerService.ExecuteWorkflowAsync<AudioWorkflow>(speech.GetSpeechPageTtsArgs()),

            _ => throw new NotSupportedException($"未対応のタスク種別または状態です: {taskType}, {state.GetType().Name}")
        };
    }

    /// <summary>
    /// 外部生成テキストの取り込みワークフローの開始
    /// </summary>
    public void StartImport(
        TaskType taskType,
        IGenerationState state,
        string? textContent = null,
        List<DialogueEntry>? podcastDialogues = null)
    {
        _ = workflowManagerService.ExecuteWorkflowAsync<ImportTextWithAudioWorkflow>(
            new ImportTextWithAudioArgs(taskType, state, textContent, podcastDialogues));
    }
}