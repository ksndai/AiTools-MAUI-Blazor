namespace AiTools.Services.Workflow;

/// <summary>
/// 要約の生成を行うワークフロー。
/// </summary>
public partial class SummaryWorkflow(
    SummaryArgs args,
    IPromptBuilderService promptBuilder,
    ITextGenerationService textGenerationService) : TypedWorkflowBase<IGenerationState>(args)
{
    public const string DefaultProcessName = "要約生成";
    public override string ProcessName => DefaultProcessName;

    public override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var state = GetLatestState();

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

        var ret = await textGenerationService.GenerateTextAsync(request, cancellationToken);

        await UpdateState(async s =>
        {
            s.Summary = ret.Text;
        }, saveImmediately: true);
    }
}