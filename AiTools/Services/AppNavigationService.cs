namespace AiTools.Services;

/// <summary>
/// アプリケーションの画面遷移を管理するインターフェース
/// </summary>
public interface IAppNavigationService
{
    /// <summary>
    /// 現在のページ滞在判定
    /// </summary>
    bool IsOnPage(AppPage page);

    /// <summary>
    /// 指定ページへの遷移
    /// </summary>
    void NavigateTo(AppPage page, NavigationParameters? parameters = null);

    /// <summary>
    /// ブラウザ履歴による戻り処理
    /// </summary>
    Task GoBackAsync();
}

/// <summary>
/// アプリケーションの画面遷移を制御するサービスの実装
/// </summary>
public partial class AppNavigationService(
    NavigationManager navigationManager,
    IJSRuntime jsRuntime,
    ILogger<AppNavigationService> logger) : IAppNavigationService
{
    /// <summary>
    /// 現在のURI
    /// </summary>
    public Uri CurrentUri => new(navigationManager.Uri);

    /// <summary>
    /// 現在の絶対パス
    /// </summary>
    public string CurrentAbsolutePath => CurrentUri.AbsolutePath;

    /// <summary>
    /// ページ一致判定
    /// </summary>
    public bool IsOnPage(AppPage page)
    {
        // ルートパスの正規化と比較処理
        var route = page.GetRoute().TrimEnd('/');
        var currentPath = CurrentAbsolutePath.TrimEnd('/');
        return currentPath.Equals(route, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 指定ページへの遷移
    /// </summary>
    public void NavigateTo(AppPage page, NavigationParameters? parameters = null)
    {
        try
        {
            // 遷移先ルートの取得
            var route = page.GetRoute();

            // 遷移用URIの構築
            var uri = parameters is not null ? BuildUriWithQuery(route, parameters) : route;

            // 画面遷移オプションの生成
            var options = new NavigationOptions
            {
                ReplaceHistoryEntry = parameters?.ReplaceHistory ?? false,
            };

            // 画面遷移の実行
            navigationManager.NavigateTo(uri, options);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Page} への遷移に失敗しました。", page);
        }
    }

    /// <summary>
    /// クエリパラメータ付きURIの生成
    /// </summary>
    private string BuildUriWithQuery(string baseRoute, NavigationParameters paramsObj)
    {
        // クエリパラメータの収集
        var queryDict = new Dictionary<string, object?>();

        if (!string.IsNullOrEmpty(paramsObj.Url))
        {
            queryDict.Add(QueryKeys.Url, paramsObj.Url);
        }

        if (paramsObj.Id.HasValue)
        {
            queryDict.Add(QueryKeys.Id, paramsObj.Id.Value);
        }

        // パラメータ有無に応じたURIの確定
        if (queryDict.Count == 0)
        {
            return baseRoute;
        }

        return navigationManager.GetUriWithQueryParameters(baseRoute, queryDict);
    }

    /// <summary>
    /// ブラウザ履歴による戻り処理
    /// </summary>
    public async Task GoBackAsync()
    {
        try
        {
            // ブラウザバックの実行
            await jsRuntime.InvokeVoidAsync("history.back");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "GoBack(history.back)の実行に失敗しました。");
        }
    }
}