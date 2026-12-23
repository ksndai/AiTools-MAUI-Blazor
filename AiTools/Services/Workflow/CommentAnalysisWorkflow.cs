namespace AiTools.Services.Workflow;

/// <summary>
/// コメントの考察を行うワークフロー。
/// </summary>
public partial class CommentAnalysisWorkflow(
    ITextGenerationService textGenerationService,
    IPromptBuilderService promptBuilder,
    CommentAnalysisArgs args) : TypedWorkflowBase<IGenerationState>(args)
{
    public const string DefaultProcessName = "コメント考察";
    public override string ProcessName => DefaultProcessName;

    public override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var state = GetLatestState();

        // コメント数チェック
        state.Comments.EnsureSufficientComments();

        var (systemPrompt, userPrompt) = promptBuilder.GetPrompts(
            Key.TaskType,
            state
        );

        var request = new TextGenerationRequest
        {
            Key = Key,
            SystemPrompt = systemPrompt,
            ChatHistory = [new(ChatRole.User, userPrompt)],
            ContentToUpload = state.ContentToUpload,
            ProcessName = ProcessName,
            ModelName = state.SelectedModel,
            ProviderType = state.ProviderType,
            ReportProgressAction = ReportProgress,
        };

        // テキスト生成処理の実行
        var ret = await textGenerationService.GenerateTextAsync(request, cancellationToken);

        await UpdateState(async s =>
        {
            s.CommentAnalysis = ret.Text;
        }, saveImmediately: true);
    }
}