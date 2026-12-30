namespace AiTools.Components.Pages;

/// <summary>
/// 外部AI連携用ページ
/// </summary>
public partial class ExternalAiPage
{
    private enum PromptTarget
    {
        System,
        User,
        Both
    }

    // 単体コピーは上部タスクカードに集約しているためプレビュー側は閲覧専用とする
    private static readonly TextDisplayOptions _promptPreviewDisplayOptions = new()
    {
        ShowCopyButton = false
    };

    [Parameter, SupplyParameterFromQuery(Name = QueryKeys.Id)]
    public Guid? Id { get; set; }

    private WorkflowSubscription? _workflowSub;

    /// <summary>
    /// 対象タスク一覧
    /// </summary>
    private readonly List<TaskType> _availableTaskTypes =
    [
        TaskType.Summary,
        TaskType.CommentAnalysis,
        TaskType.Podcast,
    ];

    /// <summary>
    /// 対象の生成状態
    /// </summary>
    private GenerationStateBase? _state;

    private bool _isLoading = true;

    private TaskType _selectedTaskType = TaskType.Summary;

    private PromptTarget _selectedPreviewTarget = PromptTarget.System;

    private string _generatedSystemPrompt = string.Empty;

    private string _generatedUserPrompt = string.Empty;

    /// <summary>
    /// 外部テキストの貼り付けが可能かどうか
    /// </summary>
    private bool CanPaste => _state?.GenerateNormalizedUrl() is not null;

    private bool IsFetchingContent =>
        _state is not null &&
        WorkflowManagerService.IsWorkflowRunning(new WorkflowKey(_state.HistoryId, TaskType.GetContent, _state.Page));

    protected override void OnInitialized()
    {
        _workflowSub = new(
            WorkflowManagerService,
            onRunning: () => InvokeAsync(StateHasChanged),
            onData: OnWorkflowDataUpdatedAsync);
    }

    public void Dispose()
    {
        _workflowSub?.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task OnWorkflowDataUpdatedAsync(Guid updatedId)
    {
        if (_state?.HistoryId != updatedId)
        {
            return;
        }

        var latest = await StateFactory.CreateStateFromHistoryAsync(updatedId);
        if (latest is not null)
        {
            _state = latest;
            RefreshPromptPreview();
            await InvokeAsync(StateHasChanged);
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        // ページ遷移中の不正な実行防止
        if (!Logic.IsOnPage(AppPage.ExternalAi))
        {
            return;
        }

        _isLoading = true;
        _state = null;

        try
        {
            if (Id.HasValue)
            {
                _state = await StateFactory.CreateStateFromHistoryAsync(Id.Value);
            }
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, "データの読み込みに失敗しました。");
        }
        finally
        {
            RefreshPromptPreview();
            _isLoading = false;
        }
    }

    private void OnTaskTypeSelected(TaskType taskType)
    {
        _selectedTaskType = taskType;
        RefreshPromptPreview();
    }

    private void RefreshPromptPreview()
    {
        (_generatedSystemPrompt, _generatedUserPrompt) = PromptBuilderService.GetPrompts(_selectedTaskType, _state);
    }

    private List<SelectableTextOption<PromptTarget>> GetPromptOptions()
    {
        var options = new List<SelectableTextOption<PromptTarget>>
        {
            new(PromptTarget.System, "システムプロンプト", _generatedSystemPrompt)
        };

        if (!string.IsNullOrEmpty(_generatedUserPrompt))
        {
            options.Add(new(PromptTarget.User, "ユーザープロンプト", _generatedUserPrompt));
        }

        return options;
    }

    private async Task CopyPromptsAsync(TaskType taskType, PromptTarget target)
    {
        var (systemPrompt, userPrompt) = PromptBuilderService.GetPrompts(taskType, _state);
        var text = target switch
        {
            PromptTarget.System => systemPrompt,
            PromptTarget.User => userPrompt,
            PromptTarget.Both => $"{systemPrompt}{Environment.NewLine}{Environment.NewLine}{userPrompt}",
            _ => throw new ArgumentOutOfRangeException(nameof(target), target, null)
        };

        await Logic.CopyToClipboardAsync(text);
    }

    private async Task PasteExternalTextAsync(TaskType taskType)
    {
        if (_state is null || Logic.WarnIfActiveWorkflow(_state.HistoryId))
        {
            return;
        }

        var rawText = await GetClipboardTextAsync();
        if (rawText is null)
        {
            return;
        }

        ParsedTaskOutput parsed;
        try
        {
            parsed = AiContentResponseParse.ParseTaskOutput(taskType, rawText);
        }
        catch (FormatException ex)
        {
            Logic.HandleError(ex, "ポッドキャストJSONの形式が正しくありません。");
            return;
        }

        if (taskType == TaskType.Podcast)
        {
            if (parsed.PodcastDialogues is null || parsed.PodcastDialogues.Count == 0)
            {
                Snackbar.Add("有効な対話データが見つかりませんでした。", Severity.Warning);
                return;
            }
        }
        else if (string.IsNullOrWhiteSpace(parsed.NormalizedText))
        {
            Snackbar.Add("有効なテキストがありません。", Severity.Warning);
            return;
        }

        if (_state.HasContent(taskType) && !await DialogService.ShowConfirmAsync(
            "外部テキストの使用確認",
            "外部テキストを使用しますか？",
            submitText: "使用",
            submitColor: Color.Warning,
            detailText: "既存の生成物の上書きや整合性の問題が発生する場合があります。"))
        {
            return;
        }

        StartWorkflowService.StartImport(taskType, _state, parsed.NormalizedText, parsed.PodcastDialogues);
    }

    /// <summary>
    /// ポッドキャストスキーマ情報の定義取得とコピー
    /// </summary>
    private async Task CopyPodcastSchemaAsync()
    {
        var schema = PromptBuilderService.GetPodcastSchema();

        var node = JsonSerializer.SerializeToNode(schema, AppJsonSerializerOptions.Pretty);
        if (node is not null)
        {
            RemoveAdditionalProperties(node);
        }

        var text = node?.ToJsonString(AppJsonSerializerOptions.Pretty) ?? string.Empty;
        await Logic.CopyToClipboardAsync(text);
    }

    private async Task ConvertPodcastJsonFromClipboardAsync()
    {
        var rawText = await GetClipboardTextAsync();
        if (rawText is null)
        {
            return;
        }

        try
        {
            var podcastText = AiContentResponseParse.ConvertPodcastJsonToText(rawText);
            await Logic.CopyToClipboardAsync(podcastText);
        }
        catch (FormatException ex)
        {
            Logic.HandleError(ex, "ポッドキャストJSONの形式が正しくありません。");
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, "変換処理中にエラーが発生しました。");
        }
    }

    private async Task<string?> GetClipboardTextAsync()
    {
        string? rawText;
        try
        {
            rawText = await Clipboard.GetTextAsync();
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, "クリップボードからの読み込みに失敗しました。");
            return null;
        }

        if (string.IsNullOrWhiteSpace(rawText))
        {
            Snackbar.Add("ペーストするテキストがありません。", Severity.Warning);
            return null;
        }

        return rawText;
    }

    /// <summary>
    /// 対象の生成ページへ遷移
    /// </summary>
    private void GoToGenerationPage()
    {
        if (_state is null)
        {
            return;
        }

        Logic.NavigateTo(_state.Page, new(_state.HistoryId));
    }

    /// <summary>
    /// JSONノード内の additionalProperties プロパティを再帰的に削除
    /// </summary>
    private static void RemoveAdditionalProperties(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            obj.Remove("additionalProperties");
            foreach (var property in obj.ToList())
            {
                if (property.Value is not null)
                {
                    RemoveAdditionalProperties(property.Value);
                }
            }
        }
        else if (node is JsonArray arr)
        {
            foreach (var item in arr)
            {
                if (item is not null)
                {
                    RemoveAdditionalProperties(item);
                }
            }
        }
    }
}