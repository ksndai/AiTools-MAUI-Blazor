namespace AiTools.Services.Base;

/// <summary>
/// 一覧画面の基底クラス
/// </summary>
public abstract class ResultListPageBase<TItem> : PageBase where TItem : class, IVirtualItem
{
    /// <summary>
    /// 仮想化リストコンポーネント
    /// </summary>
    protected AppVirtualList<TItem>? _virtualizeComponent;

    /// <summary>
    /// 選択中のページ種別フィルター
    /// </summary>
    protected AppPage? SelectedPageFilter { get; set; } = null;

    /// <summary>
    /// ページフィルター変更時のハンドラ
    /// </summary>
    protected virtual async Task OnFilterChangedAsync(AppPage? filter)
    {
        SelectedPageFilter = filter;
        await RefreshAsync();
    }

    /// <summary>
    /// データ取得処理の定義
    /// </summary>
    protected abstract ValueTask<ItemsProviderResult<TItem>> LoadItemsProvider(ItemsProviderRequest request);

    /// <summary>
    /// 画面表示データの最新化
    /// </summary>
    protected async Task RefreshAsync()
    {
        // コンポーネントの状態確認および再描画
        if (_virtualizeComponent is not null)
        {
            await _virtualizeComponent.RefreshAsync();
        }
    }

    /// <summary>
    /// 初期化時処理
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        // 基本クラスの初期化
        await base.OnInitializedAsync();

        // データの初回読み込み
        await RefreshAsync();
    }

    /// <summary>
    /// パラメータ変更時の処理
    /// </summary>
    protected override async Task OnPageParametersSetAsync()
    {
        await base.OnPageParametersSetAsync();
        await RefreshAsync();
    }

    /// <summary>
    /// 絞り込みを解除
    /// </summary>
    protected async Task ClearFilter()
    {
        Id = null;
        SelectedPageFilter = null;
        Logic.NavigateTo(Page, new(ReplaceHistory: true));
        await RefreshAsync();
    }

    /// <summary>
    /// 削除処理の実行
    /// </summary>
    protected async Task ExecuteDeleteActionAsync(
        string dialogTitle,
        string message,
        string detailText,
        string submitText,
        Func<Task> deleteAction,
        string errorMessage)
    {
        // 確認ダイアログの表示およびユーザーによるキャンセルの判定
        if (!await Deps.DialogService.ShowConfirmAsync(
            dialogTitle,
            message,
            submitText: submitText,
            submitColor: Color.Error,
            detailText: detailText))
        {
            return;
        }

        try
        {
            // 削除処理の実行
            await deleteAction();
        }
        catch (Exception ex)
        {
            // 例外発生時のエラーハンドリング
            Logic.HandleError(ex, errorMessage);
        }
        finally
        {
            // 表示データの更新
            await RefreshAsync();
        }
    }
}
