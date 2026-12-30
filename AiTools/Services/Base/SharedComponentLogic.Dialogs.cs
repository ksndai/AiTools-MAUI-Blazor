namespace AiTools.Services.Base;

public partial class SharedComponentLogic
{
    /// <summary>
    /// クリップボードからの文字列取得とアクションの実行
    /// </summary>
    public async Task PasteFromClipboardAsync(Func<string, Task> action)
    {
        try
        {
            // クリップボードデータの取得
            var text = await clipboard.GetTextAsync();
            if (!string.IsNullOrWhiteSpace(text))
            {
                await action(text);
                snackbar.Add("クリップボードからペーストしました。", Severity.Success);
                return;
            }
            snackbar.Add("ペーストするテキストがありません。", Severity.Warning);
        }
        catch (Exception ex)
        {
            HandleError(ex, "クリップボードからのペーストに失敗しました。");
        }
    }

    /// <summary>
    /// 文字列のクリップボードへのコピー処理
    /// </summary>
    public async Task CopyToClipboardAsync(string? text)
    {
        try
        {
            // 未入力チェック
            if (string.IsNullOrWhiteSpace(text))
            {
                snackbar.Add("コピーするテキストがありません。", Severity.Warning);
                return;
            }
            await clipboard.SetTextAsync(text);
            snackbar.Add("クリップボードにコピーしました。", Severity.Success);
        }
        catch (Exception ex)
        {
            HandleError(ex, "クリップボードへのコピーに失敗しました。");
        }
    }

    /// <summary>
    /// ログ表示ダイアログの表示処理
    /// </summary>
    public async Task OpenLogDialogAsync(LogType? type = null)
    {
        var options = new DialogOptions { FullScreen = true };
        var parameters = new DialogParameters<LogDisplayDialog>
        {
            { x => x.Type, type ?? LogType.App }
        };
        await dialogService.ShowAsync<LogDisplayDialog>("ログ確認", parameters, options);
    }

    /// <summary>
    /// LLM実行ログ・プロンプト確認ダイアログの表示処理
    /// </summary>
    public async Task OpenLlmExecutionLogDialogAsync(Guid id, TaskType? initialTaskType = null)
    {
        var options = new DialogOptions { FullScreen = true };
        var parameters = new DialogParameters<LlmExecutionLogDialog>
        {
            { x => x.Id, id },
            { x => x.InitialTaskType, initialTaskType }
        };

        await dialogService.ShowAsync<LlmExecutionLogDialog>("AI実行ログ", parameters, options);
    }

    /// <summary>
    /// 音声ファイルのローカル保存
    /// </summary>
    public async Task DownloadAudioAsync(Guid audioId, string fileName)
    {
        try
        {
            var success = await audioFileManager.DownloadAudioAsync(audioId, fileName);
            if (success)
            {
                snackbar.Add($"保存しました。", Severity.Success);
            }
        }
        catch (Exception ex)
        {
            // 保存失敗時のエラーハンドリング
            HandleError(ex, "ファイルの保存中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// 再実行確認ダイアログの表示
    /// </summary>
    public async Task<bool> ConfirmRetryAsync()
    {
        // ユーザー確認の実行
        return await dialogService.ShowConfirmAsync(
            "再実行確認",
            $"再実行しますか？",
            submitText: "再実行",
            submitColor: Color.Warning,
            detailText: "既存の生成物との整合性が失われる場合があります。");
    }
}