namespace AiTools.Components.Pages;

/// <summary>
/// 音声キャッシュの管理および表示制御を行うページクラス
/// </summary>
public partial class AudioCachePage
{
    /// <summary>
    /// ページ種別の定義
    /// </summary>
    protected override AppPage Page => AppPage.AudioCache;

    /// <summary>
    /// 仮想化コンポーネントへのデータ供給
    /// </summary>
    protected override async ValueTask<ItemsProviderResult<DisplayAudioInfo>> LoadItemsProvider(ItemsProviderRequest request)
    {
        var totalCount = await AudioFileManager.GetAudioCountAsync(SelectedPageFilter, Id);
        var items = await AudioFileManager.GetAudioFilesPagedAsync(request.StartIndex, request.Count, SelectedPageFilter, Id);
        return new ItemsProviderResult<DisplayAudioInfo>(items, totalCount);
    }

    /// <summary>
    /// 特定の音声データの削除
    /// </summary>
    private async Task DeleteAudio(AudioCacheInfo audioToDelete, string displayName)
    {
        // 表示名の短縮処理
        var shortDisplayName = DisplayTextHelper.GetDisplayShortText(displayName);

        await ExecuteDeleteActionAsync(
            "削除の確認",
            $"ファイル「{shortDisplayName}」を削除しますか？",
            "この操作は元に戻せません。",
            "削除",
            async () =>
            {
                await AudioFileManager.DeleteAudioAsync(audioToDelete.AudioId);
                Snackbar.Add("ファイルを削除しました。", Severity.Success);
            },
            "削除に失敗しました。"
        );
    }

    /// <summary>
    /// 全音声データの削除
    /// </summary>
    private async Task DeleteAllAudio()
    {
        await ExecuteDeleteActionAsync(
            "全音声削除の確認",
            "すべての音声ファイルを削除しますか？",
            "この操作は元に戻せません。",
            "すべて削除",
            async () =>
            {
                await AudioFileManager.DeleteAllAudioAsync();
                Snackbar.Add("すべてのファイルを削除しました。", Severity.Success);
            },
            "全件削除に失敗しました。"
        );
    }

    /// <summary>
    /// 音声ファイルのローカル保存
    /// </summary>
    private async Task DownloadAudioAsync(DisplayAudioInfo audio)
    {
        var descriptiveName = AudioPathHelper.GetDisplayName(audio.TaskType, audio.Title);
        await Logic.DownloadAudioAsync(audio.AudioInfo.AudioId, descriptiveName);
    }

    /// <summary>
    /// 関連するタスク詳細ページへの画面遷移
    /// </summary>
    private void GoToAssociatedPage(DisplayAudioInfo audio)
    {
        // 該当IDを引数としたナビゲーション
        Logic.NavigateTo(audio.Page, new(audio.HistoryId));
    }
}