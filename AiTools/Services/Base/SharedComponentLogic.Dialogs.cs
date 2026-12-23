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
            var text = await deps.Clipboard.GetTextAsync();
            if (!string.IsNullOrWhiteSpace(text))
            {
                await action(text);
                deps.Snackbar.Add("クリップボードからペーストしました。", Severity.Success);
                return;
            }
            deps.Snackbar.Add("ペーストするテキストがありません。", Severity.Warning);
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
                deps.Snackbar.Add("コピーするテキストがありません。", Severity.Warning);
                return;
            }
            await deps.Clipboard.SetTextAsync(text);
            deps.Snackbar.Add("クリップボードにコピーしました。", Severity.Success);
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
        await deps.DialogService.ShowAsync<LogDisplayDialog>("ログ確認", parameters, options);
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

        await deps.DialogService.ShowAsync<LlmExecutionLogDialog>("AI実行ログ", parameters, options);
    }

    /// <summary>
    /// 履歴の削除確認ダイアログの表示および一連の安全な削除処理
    /// </summary>
    public async Task<bool> ConfirmAndDeleteHistoryAsync(Guid id, string? title)
    {
        // 実行中チェック
        if (WarnIfActiveWorkflow(id))
        {
            return false;
        }

        // タイトルの短縮とダイアログ表示
        var shortDisplayName = DisplayTextHelper.GetDisplayShortText(!string.IsNullOrWhiteSpace(title) ? title : HistoryConstants.UntitledHistory);
        if (!await deps.DialogService.ShowConfirmAsync(
            "削除の確認",
            $"「{shortDisplayName}」を削除しますか？",
            submitText: "削除",
            submitColor: Color.Error,
            detailText: "関連するデータや音声も削除されます。\nこの操作は元に戻せません。"))
        {
            return false;
        }

        try
        {
            // ワークフロー停止・再生停止・DBおよび紐づく物理ファイルの削除
            await deps.HistoryManager.DeleteHistoryAsync(id);

            deps.Snackbar.Add("履歴を削除しました。", Severity.Success);
            return true;
        }
        catch (Exception ex)
        {
            HandleError(ex, "履歴の削除に失敗しました。");
            return false;
        }
    }

    /// <summary>
    /// 音声ファイルのローカル保存
    /// </summary>
    public async Task DownloadAudioAsync(Guid audioId, string fileName)
    {
        try
        {
            var success = await deps.AudioFileManager.DownloadAudioAsync(audioId, fileName);
            if (success)
            {
                deps.Snackbar.Add($"保存しました。", Severity.Success);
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
        return await deps.DialogService.ShowConfirmAsync(
            "再実行確認",
            $"再実行しますか？",
            submitText: "再実行",
            submitColor: Color.Warning,
            detailText: "既存の生成物との整合性が失われる場合があります。");
    }

    /// <summary>
    /// プロンプト生成確認ダイアログ表示処理
    /// </summary>
    public async Task OpenPromptGenerationDialogAsync(Guid id)
    {
        var options = new DialogOptions { FullScreen = true };
        var parameters = new DialogParameters<PromptGenerationDialog>
        {
            { x => x.Id, id }
        };

        await deps.DialogService.ShowAsync<PromptGenerationDialog>("プロンプト生成・確認", parameters, options);
    }
}