namespace AiTools.Components.Pages.SettingsSections;

/// <summary>
/// システムメンテナンスおよびデータ管理設定セクションの制御
/// </summary>
public partial class SystemMaintenanceSettingsSection
{
    /// <summary>
    /// アプリケーション設定データ
    /// </summary>
    [Parameter, EditorRequired]
    public AppSettings Settings { get; set; } = default!;

    /// <summary>
    /// 処理状態変更通知用コールバック
    /// </summary>
    [Parameter]
    public EventCallback<bool> IsProcessingChanged { get; set; }

    /// <summary>
    /// 設定インポート完了通知用コールバック
    /// </summary>
    [Parameter]
    public EventCallback<AppSettings> OnSettingsImported { get; set; }

    /// <summary>
    /// ログダイアログの表示
    /// </summary>
    private Task ShowLogDialog() => Logic.OpenLogDialogAsync();

    /// <summary>
    /// 処理中状態の制御と例外ハンドリングを伴う共通実行ラッパー
    /// </summary>
    private async Task RunWithProcessingAsync(Func<Task> action, string errorMessage)
    {
        try
        {
            // 処理開始状態の通知
            await IsProcessingChanged.InvokeAsync(true);
            await action();
        }
        catch (Exception ex)
        {
            // 例外発生時のハンドリング
            Logic.HandleError(ex, errorMessage);
        }
        finally
        {
            // 処理終了状態の通知
            await IsProcessingChanged.InvokeAsync(false);
        }
    }

    /// <summary>
    /// 秘匿情報の含め方に関する確認ダイアログ表示
    /// </summary>
    private async Task<bool?> ShowConfirmSecretsDialogAsync(string title)
    {
        var dialog = await DialogService.ShowAsync<ConfirmSecretsDialog>(title);
        var result = await dialog.Result;
        if (result is null || result.Canceled)
        {
            return null;
        }

        return (bool)(result.Data ?? false);
    }

    /// <summary>
    /// エクスポートオプション指定ダイアログの表示
    /// </summary>
    private async Task<ExportHistoryDialog.ExportHistoryOptions?> ShowExportHistoryDialogAsync(string title)
    {
        var dialog = await DialogService.ShowAsync<ExportHistoryDialog>(title);
        var result = await dialog.Result;
        if (result is null || result.Canceled || result.Data is not ExportHistoryDialog.ExportHistoryOptions options)
        {
            return null;
        }

        return options;
    }

    /// <summary>
    /// ログファイルのエクスポート処理
    /// </summary>
    private Task LogExport() => RunWithProcessingAsync(async () =>
    {
        // ログ書き出し処理の実行
        var result = await LogExportService.ExportLogsAsync();
        switch (result)
        {
            case LogExportResult.Success(var path):
                Snackbar.Add($"エクスポートしました。", Severity.Success);
                break;
            case LogExportResult.Cancelled:
                break;
            case LogExportResult.NotFound:
                Snackbar.Add("ログファイルが見つかりません。", Severity.Warning);
                break;
            case LogExportResult.Failure(var ex):
                Logic.HandleError(ex, "エクスポート中にエラーが発生しました。");
                break;
        }
    }, "ログエクスポート失敗");

    /// <summary>
    /// ログファイルの共有処理
    /// </summary>
    private Task ShareLogs() => RunWithProcessingAsync(async () =>
    {
        bool success = await LogExportService.ShareLogsAsync();
        if (!success)
        {
            Snackbar.Add("共有できるログファイルが見つかりません。", Severity.Warning);
        }
    }, "ログの共有に失敗しました。");

    /// <summary>
    /// アプリケーション設定のエクスポート
    /// </summary>
    private Task ExportSettings() => RunWithProcessingAsync(async () =>
    {
        var includeSecrets = await ShowConfirmSecretsDialogAsync("設定のエクスポート");
        if (includeSecrets is null)
        {
            return;
        }

        // 設定ファイルの書き出し実行
        if (await SettingsTransferService.ExportSettingsAsync(includeSecrets.Value))
        {
            Snackbar.Add("設定をエクスポートしました。", Severity.Success);
        }
    }, "エクスポートに失敗しました。");

    /// <summary>
    /// アプリケーション設定の共有
    /// </summary>
    private Task ShareSettings() => RunWithProcessingAsync(async () =>
    {
        var includeSecrets = await ShowConfirmSecretsDialogAsync("設定の共有");
        if (includeSecrets is null)
        {
            return;
        }

        // 設定ファイルの共有実行
        if (!await SettingsTransferService.ShareSettingsAsync(includeSecrets.Value))
        {
            Snackbar.Add("共有できる設定ファイルが見つからないか、エラーが発生しました。", Severity.Warning);
        }
    }, "設定の共有に失敗しました。");

    /// <summary>
    /// アプリケーション設定のインポート
    /// </summary>
    private Task ImportSettings() => RunWithProcessingAsync(async () =>
    {
        // ファイル選択UIの表示
        var result = await FilePicker.PickAsync(new PickOptions
        {
            PickerTitle = "設定ファイル(.json)を選択してください",
            FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
            {
                { DevicePlatform.Android, (string[])[ "application/json" ] },
                { DevicePlatform.WinUI, (string[])[ ".json" ] }
            })
        });

        // 未選択時の処理中断
        if (result is null)
        {
            return;
        }

        // 選択ファイルの読み込みとメモリ展開
        await using var stream = await result.OpenReadAsync();
        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream);
        memoryStream.Position = 0;

        // 設定データへのデシリアライズと反映通知
        var (newSettings, clearedItems) = await SettingsTransferService.ImportSettingsAsync(memoryStream);
        await OnSettingsImported.InvokeAsync(newSettings);

        Snackbar.Add("設定をインポートしました。\n保存するまで変更は確定されません。", Severity.Info);

        // 無効化された項目があればスナックバーで通知
        foreach (var item in clearedItems)
        {
            Snackbar.Add($"現在の環境で使用できない「{item}」をクリアしました。", Severity.Warning);
        }
    }, "インポートに失敗しました。");

    /// <summary>
    /// 履歴データのエクスポート
    /// </summary>
    private Task ExportHistory() => RunWithProcessingAsync(async () =>
    {
        var options = await ShowExportHistoryDialogAsync("履歴のエクスポート");
        if (options is null)
        {
            return;
        }

        // アーカイブファイルの生成
        var zipPath = await HistoryTransferService.ExportHistoryToZipAsync(options.IncludeAudio, options.MaxCount);
        if (string.IsNullOrEmpty(zipPath))
        {
            Snackbar.Add("エクスポートする履歴がありません。", Severity.Info);
            return;
        }

        try
        {
            // 生成されたファイルの永続保存処理
            await using var stream = FileStreamFactory.CreateAsyncReader(zipPath);
            var fileName = $"AiTools_History_{DateTime.Now.ToFileNameString()}.zip";
            var saveResult = await FileSaver.SaveToDownloadsAsync(fileName, stream);

            if (saveResult.IsSuccessful)
            {
                Snackbar.Add("履歴をエクスポートしました。", Severity.Success);
            }
        }
        finally
        {
            // 一時ファイルの削除
            FileHelper.DeleteFileSafe(zipPath);
        }
    }, "履歴のエクスポートに失敗しました。");

    /// <summary>
    /// 履歴データの共有
    /// </summary>
    private Task ShareHistory() => RunWithProcessingAsync(async () =>
    {
        var options = await ShowExportHistoryDialogAsync("履歴の共有");
        if (options is null)
        {
            return;
        }

        // アーカイブファイルの生成と共有実行
        if (!await HistoryTransferService.ShareHistoryAsync(options.IncludeAudio, options.MaxCount))
        {
            Snackbar.Add("共有する履歴がありませんでした。", Severity.Info);
        }
    }, "履歴の共有に失敗しました。");

    /// <summary>
    /// 履歴データのインポート
    /// </summary>
    private Task ImportHistory() => RunWithProcessingAsync(async () =>
    {
        string? tempFilePath = null;
        try
        {
            // アーカイブファイル選択UIの表示
            var result = await FilePicker.PickAsync(new PickOptions
            {
                PickerTitle = "履歴ファイル(.zip)を選択してください",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.Android, (string[])[ "application/zip", "application/x-zip-compressed" ] },
                    { DevicePlatform.WinUI, (string[])[ ".zip" ] },
                })
            });

            // 未選択時の処理中断
            if (result is null)
            {
                return;
            }

            // インポート用一時ファイルの作成
            await using var stream = await result.OpenReadAsync();
            tempFilePath = Path.Combine(FileSystem.CacheDirectory, $"import_{Guid.NewGuid()}.zip");

            await using (var tempFileStream = FileStreamFactory.CreateAsyncWriter(tempFilePath))
            {
                await stream.CopyToAsync(tempFileStream);
            }

            // アーカイブからの履歴復元実行
            await using var zipFileStream = FileStreamFactory.CreateAsyncReader(tempFilePath);
            int addedCount = await HistoryTransferService.ImportHistoryFromZipAsync(zipFileStream);

            // インポート件数に応じた通知
            if (addedCount > 0)
            {
                Snackbar.Add($"{addedCount} 件の履歴をインポートしました。", Severity.Success, options =>
                {
                    options.OnClick = async (s) =>
                    {
                        Logic.NavigateTo(AppPage.History);
                    };
                });
            }
            else
            {
                Snackbar.Add("新しく追加された履歴はありませんでした。", Severity.Info);
            }
        }
        finally
        {
            // インポート用一時ファイルのクリーンアップ
            FileHelper.DeleteFileSafe(tempFilePath);
        }
    }, "履歴のインポートに失敗しました。");
}
