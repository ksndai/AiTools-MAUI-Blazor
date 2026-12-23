namespace AiTools.Services.Workflow;

public partial class PodcastWorkflow(
    ITextGenerationService textGenerationService,
    IPromptBuilderService promptBuilder,
    PodcastArgs args) : TypedWorkflowBase<IGenerationState>(args)
{
    public const string DefaultProcessName = "ポッドキャスト生成";
    public override string ProcessName => DefaultProcessName;

    public override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var state = GetLatestState();

        // コメント数チェック
        state.Comments.EnsureSufficientComments();

        var podcastSchema = promptBuilder.GetPodcastSchema();

        var (systemPrompt, userPrompt) = promptBuilder.GetPrompts(
            Key.TaskType,
            state
        );

        var dateTime = DateTime.Now;

        var request = new TextGenerationRequest
        {
            Key = Key,
            SystemPrompt = systemPrompt,
            ChatHistory = { new(ChatRole.User, userPrompt) },
            ContentToUpload = state.ContentToUpload,
            Schema = podcastSchema,
            ProcessName = ProcessName,
            ModelName = state.SelectedModel,
            ProviderType = state.ProviderType,
            ReportProgressAction = ReportProgress
        };

        var podcast = await textGenerationService.GenerateTextAsync(request, cancellationToken);

        var ret = AiContentResponseParse.ParsePodcastDialogue(podcast.Text, dateTime);
        await UpdateState(async s =>
        {
            s.PodcastDialogues = ret;
        }, saveImmediately: true);
    }
}