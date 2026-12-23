namespace AiTools.Components.Pages;

/// <summary>
/// 外部ニュースサイトのランキング情報表示および管理の制御
/// </summary>
public partial class YahooList
{
    /// <summary>
    /// 表示名称とパス情報の管理用レコード
    /// </summary>
    private record CategoryInfo(string DisplayName, string PathSegment);

    /// <summary>
    /// ページの状態永続化用データ構造
    /// </summary>
    private record YahooListPersistence(int RankingIndex, string CategoryPath);

    /// <summary>
    /// ページ種別の定義
    /// </summary>
    protected override AppPage Page => AppPage.YahooList;

    /// <summary>
    /// 選択中のランキング分類
    /// </summary>
    private RankingType _selectedRankingType = RankingType.Comment;

    /// <summary>
    /// 選択中のニュースカテゴリ情報
    /// </summary>
    private CategoryInfo _selectedCategory = new("総合", "");

    /// <summary>
    /// ランキング種別の定義
    /// </summary>
    private enum RankingType
    {
        Comment,
        Access
    }

    /// <summary>
    /// 利用可能なカテゴリ一覧の定義
    /// </summary>
    private readonly List<CategoryInfo> _categories =
    [
        new("総合", ""),
        new("国内", "domestic"),
        new("国際", "world"),
        new("経済", "business"),
        new("エンタメ", "entertainment"),
        new("スポーツ", "sports"),
        new("IT・科学", "it-science"),
        new("ライフ", "life"),
        new("地域", "local"),
    ];

    /// <summary>
    /// アクセス数順ランキングのベースURL
    /// </summary>
    private const string NewsAccessRankingUrl = "https://news.yahoo.co.jp/ranking/access/news";

    /// <summary>
    /// コメント数順ランキングのベースURL
    /// </summary>
    private const string NewsCommentRankingUrl = "https://news.yahoo.co.jp/ranking/comment";

    /// <summary>
    /// コンポーネント初期化時のデータ復元および取得実行
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        // 基本初期化処理の実行
        await base.OnInitializedAsync();

        // 永続化データの読み込み
        await LoadStateAsync();

        // ニュース一覧の取得開始
        await LoadNewsAsync();
    }

    /// <summary>
    /// 保存済みページ状態の復元処理
    /// </summary>
    private async Task LoadStateAsync()
    {
        // 外部ストレージからのデータ取得
        var saved = await StorageService.LoadAsync<YahooListPersistence>(StorageKeys.PageState.YahooList);
        if (saved is null)
        {
            return;
        }

        // 有効なランキング設定の適用
        if (Enum.IsDefined((RankingType)saved.RankingIndex))
        {
            _selectedRankingType = (RankingType)saved.RankingIndex;
        }

        // カテゴリ設定の特定と適用
        var category = _categories.FirstOrDefault(c => c.PathSegment == saved.CategoryPath);
        if (category is not null)
        {
            _selectedCategory = category;
        }
    }

    /// <summary>
    /// 現在の選択状態の永続化処理
    /// </summary>
    private async Task SaveStateAsync()
    {
        var stateToSave = new YahooListPersistence((int)_selectedRankingType, _selectedCategory.PathSegment);
        await StorageService.SaveAsync(StorageKeys.PageState.YahooList, stateToSave);
    }

    /// <summary>
    /// ランキング分類変更時の非同期処理
    /// </summary>
    private async Task OnRankingChangedAsync(RankingType type)
    {
        // 選択状態の更新と保存
        _selectedRankingType = type;
        await SaveStateAsync();

        // データの再読み込み
        await LoadNewsAsync();
    }

    /// <summary>
    /// カテゴリ変更時の非同期処理
    /// </summary>
    private async Task OnCategoryChangedAsync(CategoryInfo category)
    {
        // 選択情報の更新と保存
        _selectedCategory = category;
        await SaveStateAsync();

        // データの再読み込み
        await LoadNewsAsync();
    }

    /// <summary>
    /// 条件に合致するニュースデータの取得と反映
    /// </summary>
    private async Task LoadNewsAsync()
    {
        // ランキング種別に応じた基点URLの選択
        string baseUrl = _selectedRankingType == RankingType.Access
            ? NewsAccessRankingUrl
            : NewsCommentRankingUrl;

        // パスセグメントを結合したリクエストURLの生成
        string finalUrl = baseUrl;
        if (!string.IsNullOrEmpty(_selectedCategory.PathSegment))
        {
            finalUrl = $"{baseUrl}/{_selectedCategory.PathSegment}";
        }

        // 基底クラスを利用した非同期ロード処理の実行
        await LoadDataAsync(token => YahooNewsService.FetchNewsListAsync(finalUrl, token));
    }

    /// <summary>
    /// 最新のニュース情報への更新処理
    /// </summary>
    protected override async Task ReloadDataAsync()
    {
        // 取得処理の再実行
        await LoadNewsAsync();
    }

    /// <summary>
    /// 記事選択時の詳細画面への遷移制御
    /// </summary>
    private void OnArticleClick(Guid id, string url)
    {
        // 履歴の存在有無に応じた遷移先の分岐
        if (id != Guid.Empty)
        {
            // 既存履歴への遷移
            Logic.NavigateTo(AppPage.Yahoo, new(id));
        }
        else
        {
            // 新規対象URLへの遷移
            Logic.NavigateTo(AppPage.Yahoo, new(Url: url));
        }
    }
}