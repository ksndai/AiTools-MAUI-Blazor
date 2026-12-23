namespace AiTools.Services.Base;

/// <summary>
/// コンポーネント間で共有される共通ロジックの管理クラス
/// </summary>
public partial class SharedComponentLogic(ILogger logger, SharedComponentLogicDependencies deps) : IAsyncDisposable
{
    /// <summary>
    /// ログ出力サービスの参照
    /// </summary>
    private readonly ILogger _logger = logger;

    /// <summary>
    /// ワークフロー状態変更時のコールバック
    /// </summary>
    private Func<IStateUpdateCommand, Task>? _onWorkflowStateChangedCallback;

    /// <summary>
    /// UI更新要求時のコールバック
    /// </summary>
    private Func<Task>? _onUIUpdateRequired;

    /// <summary>
    /// リソースの破棄状態フラグ
    /// </summary>
    private bool _isDisposed = false;

    /// <summary>
    /// 現在のアプリケーション設定
    /// </summary>
    public AppSettings Settings => deps.SettingsService.GetCurrentSettings();

    /// <summary>
    /// アクティブなワークフローが存在するかの判定
    /// </summary>
    public bool HasAnyActiveWorkflows => deps.WorkflowManagerService.HasAnyActiveWorkflows();

    /// <summary>
    /// 指定されたIDに関連するアクティブなワークフローが存在するかの判定
    /// </summary>
    public bool HasActiveWorkflow(Guid id) => deps.WorkflowManagerService.HasActiveWorkflow(id);

    /// <summary>
    /// 指定されたIDに関連するアクティブなワークフローが存在する場合、警告メッセージを表示して true を返します。
    /// </summary>
    public bool WarnIfActiveWorkflow(Guid id)
    {
        if (!HasActiveWorkflow(id))
        {
            return false;
        }

        deps.Snackbar.Add("処理実行中です。", Severity.Warning);
        return true;
    }

    /// <summary>
    /// イベント通知用コールバックの登録
    /// </summary>
    public void Setup(
        Func<Task> onUIUpdateRequired,
        Func<IStateUpdateCommand, Task>? onWorkflowStateChanged = null)
    {
        _onUIUpdateRequired = onUIUpdateRequired;
        _onWorkflowStateChangedCallback = onWorkflowStateChanged;
    }

    /// <summary>
    /// 各種サービスのイベント購読設定
    /// </summary>
    public async Task InitializeAsync()
    {
        // 各種状態変更イベントのハンドラ登録
        deps.UiState.OnBreakpointChanged += HandleBreakpointChanged;
        deps.WorkflowStateService.OnStateChanged += HandleWorkflowStateChanged;
        await Task.CompletedTask;
    }

    /// <summary>
    /// ブレイクポイント変更時の処理
    /// </summary>
    private async Task HandleBreakpointChanged()
    {
        if (!_isDisposed && _onUIUpdateRequired is not null)
        {
            await _onUIUpdateRequired();
        }
    }

    /// <summary>
    /// ワークフロー状態変更時の処理
    /// </summary>
    private async Task HandleWorkflowStateChanged(IStateUpdateCommand command)
    {
        // 外部コールバックの実行およびUI更新通知
        if (!_isDisposed && _onWorkflowStateChangedCallback is not null)
        {
            await _onWorkflowStateChangedCallback(command);
        }
    }

    /// <summary>
    /// ログ出力およびユーザーへのエラー通知処理
    /// </summary>
    public void HandleError(Exception? ex, string userMessage, [CallerMemberName] string caller = "")
    {
        _logger.LogError(ex, "{Caller}: {Message}", caller, userMessage);
        deps.Snackbar.Add(userMessage, Severity.Error);
    }

    /// <summary>
    /// 指定ページへの遷移処理
    /// </summary>
    public void NavigateTo(AppPage page, NavigationParameters? parameters = null) =>
        deps.NavigationService.NavigateTo(page, parameters);

    /// <summary>
    /// システムブラウザでのURLオープン処理
    /// </summary>
    public async Task OpenAsync(string? urlToOpen)
    {
        // パラメータの妥当性確認
        if (string.IsNullOrEmpty(urlToOpen))
        {
            deps.Snackbar.Add($"URLが空です。", Severity.Warning);
            return;
        }
        try
        {
            // ブラウザ起動設定の構築と実行
            await deps.Browser.OpenAsync(new Uri(urlToOpen), new BrowserLaunchOptions
            {
                LaunchMode = BrowserLaunchMode.SystemPreferred,
                TitleMode = BrowserTitleMode.Show,
                Flags = BrowserLaunchFlags.None
            });
        }
        catch (Exception ex)
        {
            HandleError(ex, "ブラウザでURLを開けませんでした。");
        }
    }

    /// <summary>
    /// 外部アプリケーションでのファイルオープン処理
    /// </summary>
    public async Task OpenFileAsync(string? filePath)
    {
        // パラメータの妥当性確認
        if (string.IsNullOrEmpty(filePath))
        {
            deps.Snackbar.Add($"ファイルパスが空です。", Severity.Warning);
            return;
        }
        try
        {
            // ファイルランチャーの呼び出し
            var result = await deps.Launcher.OpenAsync(new OpenFileRequest { File = new ReadOnlyFile(filePath) });
            if (!result)
            {
                deps.Snackbar.Add("ファイルを開けるアプリが見つかりませんでした。", Severity.Warning);
            }
        }
        catch (Exception ex)
        {
            HandleError(ex, "ファイルを開く際にエラーが発生しました。");
        }
    }

    /// <summary>
    /// ブラウザ履歴を1つ戻す処理
    /// </summary>
    public async Task GoBack()
    {
        await deps.NavigationService.GoBackAsync();
    }

    /// <summary>
    /// テキスト生成処理前の検証
    /// </summary>
    public bool ValidateForExecution(IGenerationState state, TaskType taskType)
    {
        if (WarnIfActiveWorkflow(state.HistoryId))
        {
            return false;
        }

        var validationError = state.ValidateForExecution(taskType);
        if (validationError is not null)
        {
            deps.Snackbar.Add(validationError, Severity.Warning);
            return false;
        }

        return true;
    }

    /// <summary>
    /// リソースの破棄およびイベントの購読解除処理
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        // 二重破棄の防止
        if (_isDisposed)
        {
            return;
        }
        _isDisposed = true;

        // イベントハンドラの解除
        deps.UiState.OnBreakpointChanged -= HandleBreakpointChanged;
        deps.WorkflowStateService.OnStateChanged -= HandleWorkflowStateChanged;

        GC.SuppressFinalize(this);
    }
}