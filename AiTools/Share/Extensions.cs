namespace AiTools.Share;

/// <summary>
/// 確認ダイアログ表示用の拡張メソッド
/// </summary>
public static class DialogServiceExtensions
{
    /// <summary>
    /// 確認ダイアログを表示し、ユーザーが確定操作を行ったかを返却します
    /// </summary>
    public static async Task<bool> ShowConfirmAsync(
        this IDialogService dialogService,
        string title,
        string message,
        string submitText = "OK",
        Color submitColor = Color.Primary,
        string detailText = "")
    {
        var parameters = new DialogParameters<ConfirmDialog>
        {
            { x => x.Message, message },
            { x => x.DetailText, detailText },
            { x => x.SubmitText, submitText },
            { x => x.SubmitColor, submitColor }
        };

        var dialog = await dialogService.ShowAsync<ConfirmDialog>(title, parameters);
        var result = await dialog.Result;
        return result is { Canceled: false };
    }
}

/// <summary>
/// ファイル保存機能用の拡張メソッド
/// </summary>
public static class FileSaverExtensions
{
    /// <summary>
    /// プラットフォームの初期ダウンロードパスを考慮してファイルを保存します
    /// </summary>
    public static Task<FileSaverResult> SaveToDownloadsAsync(
        this IFileSaver fileSaver,
        string fileName,
        Stream stream)
    {
        var initialPath = FileHelper.GetInitialDownloadPath();
        return !string.IsNullOrEmpty(initialPath)
            ? fileSaver.SaveAsync(initialPath, fileName, stream)
            : fileSaver.SaveAsync(fileName, stream);
    }
}

/// <summary>
/// AIモデルおよびプロバイダー選択状態に関する拡張メソッド
/// </summary>
public static class AiSelectorStateExtensions
{
    /// <summary>
    /// デフォルト設定の適用
    /// </summary>
    public static void ApplyDefaultSettings(this IAiSelectorState state, AiSettings aiSettings)
    {
        state.ChangeProvider(aiSettings.SelectedProvider, aiSettings);
    }

    /// <summary>
    /// プロバイダーの変更と関連設定およびデフォルトモデルの更新
    /// </summary>
    public static void ChangeProvider(this IAiSelectorState state, AiProviderType newProvider, AiSettings aiSettings)
    {
        // プロバイダーの更新
        state.ProviderType = newProvider;

        // プロバイダー変更時のコールバックの呼び出し
        state.OnProviderChanged(newProvider);

        // プロバイダーに応じたデフォルトモデルの適用
        state.SelectedModel = aiSettings.GetDefaultModel(newProvider);
    }
}
