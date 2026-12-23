namespace AiTools.Components.Pages;

/// <summary>
/// 外部AI連携用ページ
/// </summary>
public partial class ExternalAiPage
{
    /// <summary>
    /// 現在のページ種別
    /// </summary>
    protected override AppPage Page => AppPage.ExternalAi;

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
    private IGenerationState? _state;

    /// <summary>
    /// 読み込み中フラグ
    /// </summary>
    private bool _isLoading = true;

    /// <summary>
    /// 外部テキストの貼り付けが可能かどうか
    /// </summary>
    private bool CanPaste => _state?.GenerateNormalizedUrl() is not null;

    /// <summary>
    /// コンテンツ取得ワークフローが実行中かどうか
    /// </summary>
    private bool IsFetchingContent =>
        _state is not null &&
        WorkflowManagerService.IsWorkflowRunning(new WorkflowKey(_state.HistoryId, TaskType.GetContent, _state.Page));

    /// <summary>
    /// パラメータ設定時のデータ初期化処理
    /// </summary>
    protected override async Task OnPageParametersSetAsync()
    {
        await base.OnPageParametersSetAsync();

        _isLoading = true;
        _state = null;

        try
        {
            if (Id.HasValue)
            {
                _state = WorkflowStateService.Get<IGenerationState>(Id.Value)
                    ?? await StateFactory.CreateStateFromHistoryAsync(Id.Value);
            }
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, "データの読み込みに失敗しました。");
        }
        finally
        {
            _isLoading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// プロンプトをクリップボードへコピー
    /// </summary>
    private async Task CopyPromptsAsync(TaskType taskType, bool copySystemPrompt)
    {
        var (systemPrompt, userPrompt) = PromptBuilderService.GetPrompts(taskType, _state);
        await Logic.CopyToClipboardAsync(copySystemPrompt ? systemPrompt : userPrompt);
    }

    /// <summary>
    /// クリップボードの外部生成テキストを検証・整形して取り込む
    /// </summary>
    private async Task PasteExternalTextAsync(TaskType taskType)
    {
        if (_state is null || Logic.WarnIfActiveWorkflow(_state.HistoryId))
        {
            return;
        }

        string? rawText;
        try
        {
            rawText = await Clipboard.GetTextAsync();
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, "クリップボードからの読み込みに失敗しました。");
            return;
        }

        if (string.IsNullOrWhiteSpace(rawText))
        {
            Snackbar.Add("ペーストするテキストがありません。", Severity.Warning);
            return;
        }

        var prepared = TextCleaner.PrepareText(rawText);
        string? textContent = prepared;
        List<DialogueEntry>? dialogues = null;

        if (taskType == TaskType.Podcast)
        {
            try
            {
                dialogues = AiContentResponseParse.ParsePodcastDialogue(prepared);
            }
            catch (FormatException ex)
            {
                Logic.HandleError(ex, "ポッドキャストJSONの形式が正しくありません。");
                return;
            }

            if (dialogues.Count == 0)
            {
                Snackbar.Add("有効な対話データが見つかりませんでした。", Severity.Warning);
                return;
            }
        }
        else if (string.IsNullOrWhiteSpace(textContent))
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

        StartWorkflowService.StartImport(taskType, _state, textContent, dialogues);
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
    /// ワークフローの状態更新時
    /// </summary>
    protected override async Task OnWorkflowStateChanged(IStateUpdateCommand command)
    {
        if (_state is not null && command.Key.Id == _state.HistoryId)
        {
            await command.TryApply(_state);
            await InvokeAsync(StateHasChanged);
        }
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