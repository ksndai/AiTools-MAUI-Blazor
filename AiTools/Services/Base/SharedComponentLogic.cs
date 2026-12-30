namespace AiTools.Services.Base;

/// <summary>
/// コンポーネント間で共有される共通ロジックの管理クラス
/// </summary>
public partial class SharedComponentLogic(
    IAppNavigationService navigationService,
    IDialogService dialogService,
    ISnackbar snackbar,
    IBrowser browser,
    IClipboard clipboard,
    IAudioFileManager audioFileManager,
    IWorkflowManagerService workflowManagerService)
{
    public bool IsOnPage(AppPage page) => navigationService.IsOnPage(page);

    public bool WarnIfActiveWorkflow(Guid id)
    {
        if (!workflowManagerService.HasActiveWorkflow(id))
        {
            return false;
        }

        snackbar.Add("処理実行中です。", Severity.Warning);
        return true;
    }

    public bool ValidateForExecution(GenerationStateBase state, TaskType taskType)
    {
        if (WarnIfActiveWorkflow(state.HistoryId))
        {
            return false;
        }

        var validationError = state.ValidateForExecution(taskType);
        if (validationError is not null)
        {
            snackbar.Add(validationError, Severity.Warning);
            return false;
        }

        return true;
    }
    /// <summary>
    /// ログ出力およびユーザーへのエラー通知処理
    /// </summary>
    public void HandleError(
        Exception? ex,
        string userMessage,
        [CallerMemberName] string caller = "",
        [CallerFilePath] string filePath = "")
    {
        AppLog.Error(ex, userMessage, caller: caller, filePath: filePath);
        snackbar.Add(userMessage, Severity.Error);
    }

    /// <summary>
    /// 指定ページへの遷移処理
    /// </summary>
    public void NavigateTo(AppPage page, NavigationParameters? parameters = null) =>
        navigationService.NavigateTo(page, parameters);

    /// <summary>
    /// システムブラウザでのURLオープン処理
    /// </summary>
    public async Task OpenAsync(string? urlToOpen)
    {
        // パラメータの妥当性確認
        if (string.IsNullOrEmpty(urlToOpen))
        {
            snackbar.Add($"URLが空です。", Severity.Warning);
            return;
        }
        try
        {
            // ブラウザ起動設定の構築と実行
            await browser.OpenAsync(new Uri(urlToOpen), new BrowserLaunchOptions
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
    /// ブラウザ履歴を1つ戻す処理
    /// </summary>
    public async Task GoBack()
    {
        await navigationService.GoBackAsync();
    }
}
