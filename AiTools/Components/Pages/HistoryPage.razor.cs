namespace AiTools.Components.Pages;

/// <summary>
/// 履歴画面の制御
/// </summary>
public partial class HistoryPage
{
    /// <summary>
    /// ページ種別の定義
    /// </summary>
    protected override AppPage Page => AppPage.History;

    /// <summary>
    /// 履歴データのプロバイダー処理
    /// </summary>
    protected override async ValueTask<ItemsProviderResult<DisplayHistoryInfo>> LoadItemsProvider(ItemsProviderRequest request)
    {
        // 履歴情報の取得と返却
        var total = await HistoryService.GetHistoryCountAsync(SelectedPageFilter);
        var items = await HistoryService.GetHistoriesPagedAsync(request.StartIndex, request.Count, SelectedPageFilter);
        return new ItemsProviderResult<DisplayHistoryInfo>(items, total);
    }

    /// <summary>
    /// 指定されたIDに紐づく音声一覧に絞り込んで音声履歴ページへ遷移
    /// </summary>
    private void GoToAudioCachePage(Guid id)
    {
        Logic.NavigateTo(AppPage.AudioCache, new(Id: id));
    }

    /// <summary>
    /// 空データの括削除処理
    /// </summary>
    private async Task DeleteEmptyHistories()
    {
        await ExecuteDeleteActionAsync(
            "履歴の整理",
            $"生成結果がない履歴をすべて削除しますか？",
            "この操作は元に戻せません。",
            "削除",
            async () =>
            {
                // 不要な履歴の削除実行
                int deletedCount = await HistoryManager.DeleteEmptyHistoriesAsync();

                if (deletedCount > 0)
                {
                    Snackbar.Add($"{deletedCount}件の履歴を削除しました。", Severity.Success);
                }
                else
                {
                    Snackbar.Add("削除対象のデータはありませんでした。", Severity.Info);
                }
            },
            "履歴の削除に失敗しました。"
        );
    }

    /// <summary>
    /// 全履歴データの削除処理
    /// </summary>
    private async Task DeleteAllHistoriesAsync()
    {
        await ExecuteDeleteActionAsync(
            "全履歴削除の確認",
            $"すべての履歴と音声ファイルを削除しますか？",
            "この操作は元に戻せません。",
            "すべて削除",
            async () =>
            {
                await HistoryManager.DeleteAllHistoriesAsync();
                Snackbar.Add("すべての履歴を削除しました。", Severity.Success);
            },
            "履歴の削除に失敗しました。"
        );
    }

    /// <summary>
    /// 生成画面への遷移処理
    /// </summary>
    private void GoToGenerationPage(DisplayHistoryInfo item)
    {
        Logic.NavigateTo(item.Page, new(item.Id));
    }

    /// <summary>
    /// ページ種別に基づいた機能情報の取得
    /// </summary>
    private FeatureInfo? GetFeatureInfoByPage(AppPage page)
    {
        return FeatureService.Features.FirstOrDefault(f => f.Page == page);
    }
}