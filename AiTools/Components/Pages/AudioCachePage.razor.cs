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
    /// 画面初期化時に音声再生イベントを購読
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        AudioPlaybackService.OnPlayStarted += HandlePlaybackStateChanged;
    }

    /// <summary>
    /// 再生状態の変更を検知してリストを再読み込み
    /// </summary>
    private async Task HandlePlaybackStateChanged()
    {
        await InvokeAsync(RefreshAsync);
    }

    /// <summary>
    /// リソース解放時にイベント購読を解除
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        AudioPlaybackService.OnPlayStarted -= HandlePlaybackStateChanged;
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }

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
            """
            関連する履歴からの参照も削除されます。
            この操作は元に戻せません。
            """,
            "削除",
            async () =>
            {
                await PlaybackCleanupService.StopIfActiveAsync(audioToDelete.AudioId);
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
            $"すべての音声ファイルと関連する参照情報を削除しますか？",
            "この操作は元に戻せません。",
            "すべて削除",
            async () =>
            {
                await PlaybackCleanupService.StopAsync();
                await AudioFileManager.DeleteAllAudioAsync();
                Snackbar.Add("すべてのファイルを削除しました。", Severity.Success);
            },
            "全件削除に失敗しました。"
        );
    }

    /// <summary>
    /// キャッシュフォルダ内の再生用一時WAVデータ一括消去
    /// </summary>
    private async Task ClearAllTempWav()
    {
        await ExecuteDeleteActionAsync(
            "再生一時ファイルの整理",
            "一時的に作成された再生用ファイルをすべて削除しますか？",
            """
            この操作は元に戻せません。
            次回再生時に自動的に再作成されます。
            """,
            "一時ファイル削除",
            async () =>
            {
                await PlaybackCleanupService.StopAsync();
                WavTempManager.DeleteAllTempWavFiles();
                Snackbar.Add("一時音声ファイルをすべて削除しました。", Severity.Success);
            },
            "一時ファイルの削除に失敗しました。"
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
    /// 音声参照の有効・無効状態の反転
    /// </summary>
    private async Task ToggleAudioEnabled(DisplayAudioInfo audio)
    {
        try
        {
            // 状態更新の実行
            await AudioReferenceService.ToggleAudioReferenceEnabledAsync(audio.ReferenceId);
            // 表示の更新
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            // 変更失敗時のエラーハンドリング
            Logic.HandleError(ex, "状態の変更に失敗しました。");
        }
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