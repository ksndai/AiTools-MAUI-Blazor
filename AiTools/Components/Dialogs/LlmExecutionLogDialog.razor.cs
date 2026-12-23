namespace AiTools.Components.Dialogs;

/// <summary>
/// 表示対象のログコンテンツ種別
/// </summary>
public enum LogContentType
{
    SystemPrompt,
    UserPrompt,
    ErrorMessage,
    OutputText,
    Thought,
    RawRequest,
    RawResponse,
}

/// <summary>
/// AI生成（LLM実行）ログを確認するダイアログ
/// </summary>
public partial class LlmExecutionLogDialog
{
    /// <summary>
    /// 対象とする履歴の識別子
    /// </summary>
    [Parameter, EditorRequired] public Guid Id { get; set; }

    /// <summary>
    /// 初期表示するタスク種別
    /// </summary>
    [Parameter] public TaskType? InitialTaskType { get; set; }

    /// <summary>
    /// ベースダイアログコンポーネントへの参照
    /// </summary>
    private AppDialogBase? _base;

    /// <summary>
    /// 読み込み中フラグ
    /// </summary>
    private bool _isLoading = true;

    /// <summary>
    /// 選択可能なタスク種別一覧
    /// </summary>
    private readonly List<TaskType> _availableTaskTypes =
    [
        TaskType.Summary,
        TaskType.CommentAnalysis,
        TaskType.Podcast,
    ];

    /// <summary>
    /// タスクごとのログ件数ディクショナリ
    /// </summary>
    private Dictionary<TaskType, int> _taskLogCounts = [];

    /// <summary>
    /// 現在選択中のタスク種別
    /// </summary>
    private TaskType _selectedTaskType = TaskType.Summary;

    /// <summary>
    /// 取得したログ一覧
    /// </summary>
    private List<LlmLogDto>? _logs;

    /// <summary>
    /// 現在選択中のログ
    /// </summary>
    private LlmLogDto? _selectedLog;

    /// <summary>
    /// 選択中のコンテンツ種別
    /// </summary>
    private LogContentType _selectedContentType = LogContentType.UserPrompt;

    /// <summary>
    /// 対象履歴のページ状態
    /// </summary>
    private IGenerationState? _generationState;

    /// <summary>
    /// 初期化時のデータ取得処理
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        LlmLoggingService.OnLogAdded += HandleLogAddedAsync;

        // タスク別件数の事前取得
        _taskLogCounts = await LlmLogDbService.GetLogCountsPerTaskAsync(Id);

        // 初期選択タスクの決定
        if (InitialTaskType.HasValue && _availableTaskTypes.Contains(InitialTaskType.Value))
        {
            _selectedTaskType = InitialTaskType.Value;
        }
        else
        {
            // 未指定の場合、ログが存在するタスクを優先
            _selectedTaskType = _availableTaskTypes.FirstOrDefault(t => _taskLogCounts.GetValueOrDefault(t, 0) > 0, TaskType.Summary);
        }

        await LoadLogsAsync();

        _generationState = await StateFactory.CreateStateFromHistoryAsync(Id);
    }

    /// <summary>
    /// 外部AI連携ページへ画面遷移
    /// </summary>
    private void GoToExternalAiPage()
    {
        if (_generationState is null)
        {
            return;
        }

        _base?.Cancel();
        Logic.NavigateTo(AppPage.ExternalAi, new(Id));
    }

    /// <summary>
    /// 対象のページへ画面遷移
    /// </summary>
    private void GoToGenerationPage()
    {
        if (_generationState is null)
        {
            return;
        }

        _base?.Cancel();
        Logic.NavigateTo(_generationState.Page, new(Id));
    }

    /// <summary>
    /// ログ追加イベントのハンドラ
    /// </summary>
    private async Task HandleLogAddedAsync(LlmLogDto log)
    {
        if (log.HistoryId == Id)
        {
            _taskLogCounts = await LlmLogDbService.GetLogCountsPerTaskAsync(Id);
            if (log.TaskType == _selectedTaskType)
            {
                await LoadLogsAsync();
            }
            else
            {
                await InvokeAsync(StateHasChanged);
            }
        }
    }

    /// <summary>
    /// タスク種別変更時の処理
    /// </summary>
    private async Task OnTaskTypeSelected(TaskType taskType)
    {
        if (_selectedTaskType != taskType)
        {
            _selectedTaskType = taskType;
            _selectedLog = null;
            await LoadLogsAsync();
        }
    }

    /// <summary>
    /// ログの再読み込み処理
    /// </summary>
    private async Task LoadLogsAsync()
    {
        try
        {
            _isLoading = true;
            await InvokeAsync(StateHasChanged);

            Guid previousSelectedId = _selectedLog?.Id ?? Guid.Empty;

            _logs = await LlmLogDbService.GetLogsAsync(Id, _selectedTaskType);
            _selectedLog = _logs.FirstOrDefault(l => l.Id == previousSelectedId) ?? _logs.FirstOrDefault();
            _selectedContentType = GetContentOptions().FirstOrDefault()?.Key ?? LogContentType.UserPrompt;
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "実行ログの再読み込みに失敗しました。");
        }
        finally
        {
            _isLoading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// ドロップダウンでのログ切り替え処理
    /// </summary>
    private async Task OnLogSelectionChanged(Guid selectedId)
    {
        _selectedLog = _logs?.FirstOrDefault(l => l.Id == selectedId);
        _selectedContentType = GetContentOptions().FirstOrDefault()?.Key ?? LogContentType.UserPrompt;
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// 現在のログから表示可能な選択肢リストを生成
    /// </summary>
    private List<SelectableTextOption<LogContentType>> GetContentOptions()
    {
        if (_selectedLog is null)
        {
            return [];
        }

        string outputLang = _selectedLog.TaskType == TaskType.Podcast ? "json" : "markdown";

        var options = new List<SelectableTextOption<LogContentType>>();

        if (!string.IsNullOrEmpty(_selectedLog.SystemPrompt))
        {
            options.Add(new(LogContentType.SystemPrompt, "システムプロンプト", _selectedLog.SystemPrompt, Language: "markdown"));
        }
        if (!string.IsNullOrEmpty(_selectedLog.UserPrompt))
        {
            options.Add(new(LogContentType.UserPrompt, "ユーザープロンプト", _selectedLog.UserPrompt, Language: "markdown"));
        }
        if (!_selectedLog.IsSuccess && !string.IsNullOrEmpty(_selectedLog.ErrorMessage))
        {
            options.Add(new(LogContentType.ErrorMessage, "エラーメッセージ", _selectedLog.ErrorMessage, Language: "log"));
        }
        if (!string.IsNullOrEmpty(_selectedLog.OutputText))
        {
            options.Add(new(LogContentType.OutputText, "生成結果", _selectedLog.OutputText, Language: outputLang));
        }
        if (!string.IsNullOrEmpty(_selectedLog.Thought))
        {
            options.Add(new(LogContentType.Thought, "思考プロセス", _selectedLog.Thought, Language: "markdown"));
        }
        if (!string.IsNullOrEmpty(_selectedLog.RawRequestJson))
        {
            options.Add(new(LogContentType.RawRequest, "HTTPリクエスト", _selectedLog.RawRequestJson, Language: "json"));
        }
        if (!string.IsNullOrEmpty(_selectedLog.RawResponseJson))
        {
            options.Add(new(LogContentType.RawResponse, "HTTPレスポンス", _selectedLog.RawResponseJson, Language: "json"));
        }

        return options;
    }

    /// <summary>
    /// ドロップダウン用項目の文字列整形
    /// </summary>
    private static string FormatLogDropdownItem(LlmLogDto log)
    {
        var providerName = SupportedProviders.GetDisplayName(log.ProviderType);
        if (!log.ProviderType.HasValue)
        {
            return $"{providerName} [{log.ExecutedAt.ToDisplayShortString()}]";
        }

        var status = log.IsSuccess ? "成功" : "失敗";
        var modelName = DisplayModelHelper.GetCleanModelName(log.ModelName);
        return $"{providerName} / {modelName} [{log.AttemptNumber}/{log.MaxAttempts}] [{status}]";
    }

    /// <summary>
    /// 所要時間の文字列整形
    /// </summary>
    private static string FormatDuration(long ms)
    {
        return $"{ms / 1000.0:F2}秒 ({ms:N0}ms)";
    }

    /// <summary>
    /// コンポーネント破棄時のイベントハンドラ解除
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        LlmLoggingService.OnLogAdded -= HandleLogAddedAsync;
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// 選択中のログレコードの全カラムをJSON形式でクリップボードへコピー
    /// </summary>
    private async Task CopySelectedLogAsync()
    {
        if (_selectedLog is null)
        {
            return;
        }

        try
        {
            var json = JsonSerializer.Serialize(_selectedLog, AppJsonSerializerOptions.Pretty);
            await Logic.CopyToClipboardAsync(json);
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, "JSONのコピーに失敗しました。");
        }
    }
}