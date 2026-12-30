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

    private WorkflowSubscription? _workflowSub;

    /// <summary>
    /// 状態管理インスタンス
    /// </summary>
    private YahooPageState _state = new();

    /// <summary>
    /// ニュース記事のリスト
    /// </summary>
    private List<NewsArticle>? _items;

    /// <summary>
    /// URLと履歴状態の紐付けマップ
    /// </summary>
    private Dictionary<string, UrlHistoryStatus> _urlMap = [];

    /// <summary>
    /// ロード中判定フラグ
    /// </summary>
    private bool _isLoading = false;

    /// <summary>
    /// 非同期処理のキャンセル用トークンソース
    /// </summary>
    private CancellationTokenSource? _loadCts;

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

    protected override async Task OnInitializedAsync()
    {
        _workflowSub = new(WorkflowManagerService, onData: OnWorkflowDataUpdatedAsync);

        _state = StateFactory.CreateGenerationState<YahooPageState>();
        await LoadStateAsync();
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

        // 実行中の非同期処理の破棄
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        var currentCts = new CancellationTokenSource();
        _loadCts = currentCts;
        var token = currentCts.Token;

        // 読込開始状態の通知
        _isLoading = true;
        _items = null;
        await InvokeAsync(StateHasChanged);

        try
        {
            // データのフェッチ実行
            var result = await YahooNewsService.FetchNewsListAsync(finalUrl, token);

            // 取得データの反映と状態更新
            _items = result;
            await UpdateSummarizedStatusAsync();
        }
        catch (OperationCanceledException)
        {
            // キャンセル時の例外ハンドリング
        }
        catch (Exception ex)
        {
            // エラー発生時のフォールバック処理
            _items = [];
            Logic.HandleError(ex, "データの取得に失敗しました。");
        }
        finally
        {
            if (ReferenceEquals(_loadCts, currentCts))
            {
                // 完了状態の通知
                _isLoading = false;
                await InvokeAsync(StateHasChanged);
            }
        }
    }

    private void Generate(TaskType taskType, string url)
    {
        _state.Url = url;

        if (!Logic.ValidateForExecution(_state, taskType))
        {
            return;
        }

        var newState = StateFactory.ResetExecutionState(_state);
        StartWorkflowService.Start(taskType, newState);
    }

    private async Task OnWorkflowDataUpdatedAsync(Guid _)
    {
        await UpdateSummarizedStatusAsync();
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// ステータスの更新
    /// </summary>
    private async Task UpdateSummarizedStatusAsync()
    {
        IEnumerable<string> urls = _items is { Count: > 0 }
            ? _items.Select(a => a.Url)
            : [];
        _urlMap = await HistoryService.GetUrlStatusesAsync(urls);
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

    public void Dispose()
    {
        _workflowSub?.Dispose();
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = null;
        GC.SuppressFinalize(this);
    }
}