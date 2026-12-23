namespace AiTools.Components.Shared;

/// <summary>
/// 対象ページ種別で絞り込むための共通フィルターチップセット
/// </summary>
public partial class PageFilterChipSet
{
    /// <summary>
    /// 現在選択されているページ種別
    /// </summary>
    [Parameter] public AppPage? SelectedPage { get; set; }

    /// <summary>
    /// 選択値変更時のコールバック
    /// </summary>
    [Parameter] public EventCallback<AppPage?> SelectedPageChanged { get; set; }

    /// <summary>
    /// 追加のCSSクラス
    /// </summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>
    /// フィルター対象とするページのリスト
    /// </summary>
    [Parameter] public IReadOnlyList<AppPage> TargetPages { get; set; } = (AppPage[])[AppPage.Yahoo, AppPage.YouTube, AppPage.Speech];

    /// <summary>
    /// 選択変更時の通知処理
    /// </summary>
    private async Task OnSelectionChanged(AppPage? newPage)
    {
        SelectedPage = newPage;
        await SelectedPageChanged.InvokeAsync(newPage);
    }
}