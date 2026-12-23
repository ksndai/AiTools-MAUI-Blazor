namespace AiTools.Components.Pages.SettingsSections;

/// <summary>
/// ストレージ使用量の内訳表示および一時ファイル削除を行う設定セクション
/// </summary>
public partial class StorageSettingsSection
{
    private StorageUsageReport? _report;
    private bool _isLoading;

    /// <summary>
    /// パネル展開時に最新の使用量を集計
    /// </summary>
    private async Task OnExpandedChanged(bool expanded)
    {
        if (expanded && !_isLoading)
        {
            await LoadUsageAsync();
        }
    }

    /// <summary>
    /// ストレージ使用量の再集計
    /// </summary>
    private async Task LoadUsageAsync()
    {
        if (_isLoading)
        {
            return;
        }

        _isLoading = true;
        await InvokeAsync(StateHasChanged);

        try
        {
            await RefreshReportCoreAsync();
        }
        finally
        {
            _isLoading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task RefreshReportCoreAsync()
    {
        try
        {
            _report = await StorageUsageService.GetStorageUsageAsync();
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, "ストレージ使用量の計測に失敗しました。");
        }
    }

    /// <summary>
    /// カテゴリに対応した管理画面ページの取得
    /// </summary>
    private static AppPage? GetNavigatePage(StorageCategoryType category) => category switch
    {
        StorageCategoryType.AudioCache => AppPage.AudioCache,
        StorageCategoryType.Database => AppPage.History,
        _ => null
    };

    /// <summary>
    /// 選択された一時ファイルカテゴリの削除確認と実行
    /// </summary>
    private bool CanClear => !_isLoading && !Logic.HasAnyActiveWorkflows;

    private async Task ClearCategoryAsync(StorageUsageItem item)
    {
        if (!item.IsTemporary || item.Bytes == 0 || !CanClear)
        {
            return;
        }

        if (!await DialogService.ShowConfirmAsync(
            $"{item.Name}の削除",
            $"「{item.Name}」({FileHelper.FormatFileSize(item.Bytes)}) をすべて削除しますか？",
            submitText: "削除",
            submitColor: Color.Error,
            detailText: "一時ファイルのため、必要に応じて再作成・再取得されます。"))
        {
            return;
        }

        await RunClearAsync(
            () => ClearCategoryCoreAsync(item.Category),
            $"{item.Name}を削除しました。",
            $"{item.Name}の削除に失敗しました。");
    }

    /// <summary>
    /// すべての一時ファイルカテゴリの削除確認と実行
    /// </summary>
    private async Task ClearAllTemporaryAsync()
    {
        if (_report is null || _report.TemporaryBytes == 0 || !CanClear)
        {
            return;
        }

        if (!await DialogService.ShowConfirmAsync(
            "一時ファイルの一括削除",
            $"一時ファイル ({FileHelper.FormatFileSize(_report.TemporaryBytes)}) をすべて削除しますか？",
            submitText: "すべて削除",
            submitColor: Color.Error,
            detailText: "一時ファイルのみが削除されます。\n必要に応じて再作成・再取得されます。"))
        {
            return;
        }

        var targetCategories = _report.Items
            .Where(x => x.IsTemporary && x.Bytes > 0)
            .Select(x => x.Category)
            .ToList();

        await RunClearAsync(async () =>
        {
            foreach (var category in targetCategories)
            {
                await ClearCategoryCoreAsync(category);
            }
        }, "一時ファイルをすべて削除しました。", "一時ファイルの削除に失敗しました。");
    }

    private async Task RunClearAsync(Func<Task> clearAction, string successMessage, string errorMessage)
    {
        if (!CanClear)
        {
            return;
        }

        _isLoading = true;
        await InvokeAsync(StateHasChanged);

        try
        {
            await clearAction();
            Snackbar.Add(successMessage, Severity.Success);
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, errorMessage);
        }
        finally
        {
            await RefreshReportCoreAsync();
            _isLoading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task ClearCategoryCoreAsync(StorageCategoryType category)
    {
        switch (category)
        {
            case StorageCategoryType.WavTemp:
                await PlaybackCleanupService.StopAsync();
                WavTempManager.DeleteAllTempWavFiles();
                break;
            case StorageCategoryType.YouTubeAudioTemp:
                AudioFileManager.DeleteAllYouTubeAudioFiles();
                break;
            case StorageCategoryType.OtherCache:
                await StorageUsageService.ClearOtherCacheAsync();
                break;
        }
    }

    private double GetPercentage(StorageUsageItem item) =>
        _report is { TotalBytes: > 0 } ? (double)item.Bytes / _report.TotalBytes * 100.0 : 0.0;

    private string GetSegmentStyle(StorageUsageItem item)
    {
        var widthPct = GetPercentage(item).ToString("F2", CultureInfo.InvariantCulture);
        return $"width: {widthPct}%; background-color: {GetColorCss(item.Category)};";
    }

    private static string GetColorCss(StorageCategoryType category) => category switch
    {
        StorageCategoryType.AudioCache => "var(--mud-palette-primary)",
        StorageCategoryType.Database => "var(--mud-palette-info)",
        StorageCategoryType.WavTemp => "var(--mud-palette-warning)",
        StorageCategoryType.YouTubeAudioTemp => "var(--mud-palette-secondary)",
        StorageCategoryType.AppLogs => "var(--mud-palette-tertiary)",
        StorageCategoryType.AppStorage => "var(--mud-palette-success)",
        StorageCategoryType.OtherCache => "var(--mud-palette-text-secondary)",
        _ => "var(--mud-palette-text-secondary)"
    };

    private static string GetIcon(StorageCategoryType category) => category switch
    {
        StorageCategoryType.AudioCache => Icons.Material.Filled.AudioFile,
        StorageCategoryType.Database => Icons.Material.Filled.Storage,
        StorageCategoryType.WavTemp => Icons.Material.Filled.GraphicEq,
        StorageCategoryType.YouTubeAudioTemp => Icons.Material.Filled.OndemandVideo,
        StorageCategoryType.AppLogs => Icons.Material.Filled.ReceiptLong,
        StorageCategoryType.AppStorage => Icons.Material.Filled.Settings,
        StorageCategoryType.OtherCache => Icons.Material.Filled.FolderDelete,
        _ => Icons.Material.Filled.InsertDriveFile
    };
}
