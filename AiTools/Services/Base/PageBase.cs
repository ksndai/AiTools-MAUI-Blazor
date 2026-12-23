namespace AiTools.Services.Base;

/// <summary>
/// アプリケーション内の各ページコンポーネントの基底クラス
/// </summary>
public abstract class PageBase : AppComponentBase
{
    /// <summary>
    /// クエリパラメータから渡されるID
    /// </summary>
    [Parameter, SupplyParameterFromQuery(Name = QueryKeys.Id)]
    public Guid? Id { get; set; }

    /// <summary>
    /// 現在のページの機能情報
    /// </summary>
    protected FeatureInfo? Feature => Deps.FeatureService.GetFeatureInfo(Page);

    /// <summary>
    /// 派生クラスで定義されるページの識別子
    /// </summary>
    protected abstract AppPage Page { get; }

    /// <summary>
    /// コンポーネント初期化処理
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        // FAB初期構成
        ConfigureFabs();
    }

    /// <summary>
    /// パラメータ設定時の初期化処理
    /// </summary>
    protected override async Task OnParametersSetAsync()
    {
        // ページ遷移中の不正な実行防止
        if (!Deps.NavigationService.IsOnPage(Page))
        {
            return;
        }

        await base.OnParametersSetAsync();

        // ページ固有の非同期初期化処理
        await OnPageParametersSetAsync();
    }

    /// <summary>
    /// パラメータ変更時の非同期処理
    /// </summary>
    protected virtual Task OnPageParametersSetAsync()
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// レンダリング完了後の処理
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        // 状態変化に応じたFAB更新
        ConfigureFabs();
    }

    /// <summary>
    /// フローティングアクションボタンの表示設定構成
    /// </summary>
    protected virtual void ConfigureFabs()
    {
        // すべてのFABを非表示にしてから必要なものだけを表示
        Deps.FabManager.HideAll();

        // デフォルトで戻るボタンを表示
        ShowFab(FabType.Back, Logic.GoBack);
    }

    /// <summary>
    /// 非同期アクションをコールバックとしたFAB表示
    /// </summary>
    protected void ShowFab(FabType type, Func<Task> onClick, bool enabled = true)
    {
        Deps.FabManager.Show(type, EventCallback.Factory.Create(this, onClick), enabled);
    }

    /// <summary>
    /// 指定された種別のFAB非表示処理
    /// </summary>
    protected void HideFab(FabType type)
    {
        Deps.FabManager.Hide(type);
    }
}