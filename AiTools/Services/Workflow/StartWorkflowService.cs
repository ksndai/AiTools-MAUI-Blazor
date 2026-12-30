namespace AiTools.Services.Workflow;

/// <summary>
/// 業務目的に応じた各種ワークフローの開始処理を制御するインターフェース
/// </summary>
public interface IStartWorkflowService
{
    void Start(TaskType taskType, IAudioState state);

    void StartImport(
        TaskType taskType,
        GenerationStateBase state,
        string? textContent = null,
        List<DialogueEntry>? podcastDialogues = null);
}

public class StartWorkflowService(
    IWorkflowManagerService workflowManagerService,
    ContentFetchService contentFetchService,
    IHistoryService historyService,
    IAudioFileManager audioFileManager,
    ISettingsService settingsService,
    INetworkConditionService networkService,
    ITextGenerationService textGenerationService,
    IPromptBuilderService promptBuilder,
    ILlmLogService llmLogService,
    ITtsGenerationService ttsService) : IStartWorkflowService
{
    public void Start(TaskType taskType, IAudioState state)
    {
        var id = state switch
        {
            GenerationStateBase gen => gen.HistoryId,
            SpeechPageState speech => speech.Id,
            _ => throw new NotSupportedException($"未対応のタスク種別または状態です: {taskType}, {state.GetType().Name}")
        };

        // 重複拒否時の不要なディープクローン回避
        if (workflowManagerService.HasActiveWorkflow(id))
        {
            AppLog.Warning($"同一履歴で実行中タスクがあるため重複を拒否しました: {id} ({taskType})");
            return;
        }

        // UI 側の後続変更と切り離すため、起動直前の同期フェーズでクローンを確定
        var snapshot = state.DeepClone();

        _ = (taskType, snapshot) switch
        {
            (TaskType.GetContent, GenerationStateBase gen) =>
                ExecuteContentFetchAsync(gen),

            (TaskType.Summary or TaskType.CommentAnalysis or TaskType.Podcast, GenerationStateBase gen) =>
                ExecuteTextWithAudioAsync(taskType, gen),

            (TaskType.SummaryAudio or TaskType.CommentAnalysisAudio or TaskType.PodcastAudio, GenerationStateBase gen) =>
                ExecuteAudioAsync(gen.GetAudioArgs(taskType)),

            (TaskType.SpeechAudio, SpeechPageState speech) =>
                ExecuteAudioAsync(speech.GetSpeechPageTtsArgs()),

            _ => throw new NotSupportedException($"未対応のタスク種別または状態です: {taskType}, {state.GetType().Name}")
        };
    }

    public void StartImport(
        TaskType taskType,
        GenerationStateBase state,
        string? textContent = null,
        List<DialogueEntry>? podcastDialogues = null)
    {
        if (workflowManagerService.HasActiveWorkflow(state.HistoryId))
        {
            AppLog.Warning($"同一履歴で実行中タスクがあるため重複を拒否しました: {state.HistoryId} ({taskType})");
            return;
        }

        var snapshot = state.DeepClone();
        var key = new WorkflowKey(snapshot.HistoryId, taskType, snapshot.Page);
        var processName = $"{TaskTypeDisplayHelper.GetDisplayInfo(taskType).DisplayName}取り込み";

        _ = workflowManagerService.ExecuteAsync(key, processName, snapshot.Title, async (ctx, ct) =>
        {
            ApplyImportedContent(snapshot, taskType, textContent, podcastDialogues);
            await SaveStateAsync(snapshot, ctx);
            await llmLogService.LogExternalImportAsync(key, textContent ?? string.Empty);
            await TryExecuteAutoAudioAsync(snapshot, taskType, ctx, ct);
        });
    }

    private Task ExecuteContentFetchAsync(GenerationStateBase state)
    {
        var key = new WorkflowKey(state.HistoryId, TaskType.GetContent, state.Page);
        var processName = ContentFetchService.GetProcessName(state);
        return workflowManagerService.ExecuteAsync(key, processName, state.Title, async (ctx, ct) =>
        {
            await SaveStateAsync(state, ctx);
            await contentFetchService.FetchAsync(state, ctx, () => SaveStateAsync(state, ctx), ct);
        });
    }

    private Task ExecuteTextWithAudioAsync(TaskType targetTaskType, GenerationStateBase state)
    {
        var key = new WorkflowKey(state.HistoryId, targetTaskType, state.Page);
        var processName = TaskTypeDisplayHelper.GetDisplayInfo(targetTaskType).DisplayName;

        return workflowManagerService.ExecuteAsync(key, processName, state.Title, async (ctx, ct) =>
        {
            await SaveStateAsync(state, ctx);

            if (!state.HasContentFetched)
            {
                await contentFetchService.FetchAsync(state, ctx, () => SaveStateAsync(state, ctx), ct);
            }

            await GenerateTextAndSaveAsync(key, targetTaskType, state, ctx, ct);
            await TryExecuteAutoAudioAsync(state, targetTaskType, ctx, ct);
        });
    }

    private Task ExecuteAudioAsync(AudioArgs audioArgs)
    {
        var key = new WorkflowKey(audioArgs.Id, audioArgs.TaskType, audioArgs.Page);
        return workflowManagerService.ExecuteAsync(key, audioArgs.ProcessName, audioArgs.State.Title, async (ctx, ct) =>
        {
            await SaveStateAsync(audioArgs.State, ctx);
            await RunAudioStepAsync(audioArgs, ctx, ct);
        });
    }

    private async Task GenerateTextAndSaveAsync(
        WorkflowKey key,
        TaskType targetTaskType,
        GenerationStateBase state,
        WorkflowContext context,
        CancellationToken cancellationToken)
    {
        switch (targetTaskType)
        {
            case TaskType.Summary:
            {
                var rawText = await GenerateTextAsync(key, TaskType.Summary, "要約生成", state, schema: null, context, cancellationToken);
                var parsed = AiContentResponseParse.ParseTaskOutput(TaskType.Summary, rawText);
                state.SetSummary(parsed.NormalizedText);
                await SaveStateAsync(state, context);
                break;
            }
            case TaskType.CommentAnalysis:
            {
                state.Comments.EnsureSufficientComments();
                var rawText = await GenerateTextAsync(key, TaskType.CommentAnalysis, "コメント考察", state, schema: null, context, cancellationToken);
                var parsed = AiContentResponseParse.ParseTaskOutput(TaskType.CommentAnalysis, rawText);
                state.SetCommentAnalysis(parsed.NormalizedText);
                await SaveStateAsync(state, context);
                break;
            }
            case TaskType.Podcast:
            {
                state.Comments.EnsureSufficientComments();
                var dateTime = DateTime.Now;
                var rawText = await GenerateTextAsync(key, TaskType.Podcast, "ポッドキャスト生成", state, promptBuilder.GetPodcastSchema(), context, cancellationToken);
                var parsed = AiContentResponseParse.ParseTaskOutput(TaskType.Podcast, rawText, dateTime);
                state.SetPodcastDialogues(parsed.PodcastDialogues ?? []);
                await SaveStateAsync(state, context);
                break;
            }
            default:
                throw new NotSupportedException($"未対応のタスク種別です: {targetTaskType}");
        }
    }

    private async Task<string> GenerateTextAsync(
        WorkflowKey key,
        TaskType taskType,
        string stepName,
        GenerationStateBase state,
        Schema? schema,
        WorkflowContext context,
        CancellationToken cancellationToken)
    {
        await context.EnterStepAsync(taskType, stepName);

        var (systemPrompt, userPrompt) = promptBuilder.GetPrompts(taskType, state);

        var request = new TextGenerationRequest
        {
            Key = key,
            SystemPrompt = systemPrompt,
            ChatHistory = [new(ChatRole.User, userPrompt)],
            VideoUrl = state.VideoUrl,
            Schema = schema,
            ProcessName = stepName,
            ModelName = state.SelectedModel,
            ProviderType = state.ProviderType,
            ReportProgressAction = context.ReportProgressAsync,
        };

        var result = await textGenerationService.GenerateTextAsync(request, cancellationToken);
        return result.Text;
    }

    private async Task TryExecuteAutoAudioAsync(
        GenerationStateBase state,
        TaskType targetTaskType,
        WorkflowContext context,
        CancellationToken cancellationToken)
    {
        if (!settingsService.GetCurrentSettings().Generation.AutoGenerateAudio ||
            !networkService.IsConditionMetForAutoAudioGeneration())
        {
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var audioArgs = state.GetAudioArgs(targetTaskType);
        if (audioArgs.TextItems.Count > 0)
        {
            await RunAudioStepAsync(audioArgs, context, cancellationToken);
        }
    }

    private async Task RunAudioStepAsync(
        AudioArgs audioArgs,
        WorkflowContext context,
        CancellationToken cancellationToken)
    {
        await context.EnterStepAsync(audioArgs.TaskType, audioArgs.ProcessName);

        var audioId = Guid.NewGuid();
        var generationRequest = new TtsGenerationRequest
        {
            TextItems = audioArgs.TextItems,
            ProcessName = audioArgs.ProcessName,
            ReportProgressAction = context.ReportProgressAsync,
            DestinationFilePath = AudioPathHelper.GetAudioPath(audioId)
        };

        var duration = await ttsService.GenerateAudioAsync(generationRequest, cancellationToken);

        // 履歴更新で旧音声を削除し、新音声のDB登録完了後にUIへ通知
        audioArgs.State.AudioCacheIds[audioArgs.TaskType] = audioId;
        await SaveStateAsync(audioArgs.State, context, notify: false);
        await audioFileManager.RegisterAudioAsync(audioId, audioArgs.Id, audioArgs.TaskType, duration);
        await context.NotifyDataUpdatedAsync();

        AppLog.Debug($"{audioArgs.ProcessName}完了: {audioArgs.Id}, AudioId: {audioId}");
    }

    private async Task SaveStateAsync(IAudioState state, WorkflowContext context, bool notify = true)
    {
        List<Guid> removedAudioIds = state switch
        {
            GenerationStateBase generationState => await historyService.AddHistoryAsync(
                generationState.MapStateToHistory(), generationState.AudioCacheIds),
            SpeechPageState speechState => await historyService.AddHistoryAsync(
                speechState.MapStateToHistory(), speechState.AudioCacheIds),
            _ => throw new NotSupportedException($"永続化未対応の状態型です: {state.GetType().Name}")
        };

        foreach (var oldAudioId in removedAudioIds)
        {
            await audioFileManager.DeletePhysicalFilesAsync(oldAudioId);
        }

        context.SetTitle(state.Title);

        if (notify)
        {
            await context.NotifyDataUpdatedAsync();
        }
    }

    private static void ApplyImportedContent(
        GenerationStateBase state,
        TaskType targetTaskType,
        string? textContent,
        List<DialogueEntry>? podcastDialogues)
    {
        switch (targetTaskType)
        {
            case TaskType.Summary:
                state.SetSummary(textContent);
                break;

            case TaskType.CommentAnalysis:
                state.SetCommentAnalysis(textContent);
                break;

            case TaskType.Podcast:
                state.SetPodcastDialogues(podcastDialogues ?? []);
                break;

            default:
                throw new NotSupportedException($"未対応のタスク種別です: {targetTaskType}");
        }
    }
}
