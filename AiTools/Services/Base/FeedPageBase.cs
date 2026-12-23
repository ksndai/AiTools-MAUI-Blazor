namespace AiTools.Services.Base;

/// <summary>
/// フィード系ページの基底抽象クラス
/// </summary>
public abstract class FeedPageBase<TItem, TState> : PageBase, IAsyncDisposable
    where TItem : class, IFeedItem
    where TState : class, IGenerationState, new()
{
    /// <summary>
    /// 状態管理インスタンス
    /// </summary>
    protected TState state = new();

    /// <summary>
    /// フィードアイテムのリスト
    /// </summary>
    protected List<TItem>? items;

    /// <summary>
    /// URLと履歴状態の紐付けマップ
    /// </summary>
    protected Dictionary<string, UrlHistoryStatus> urlMap = [];

    /// <summary>
    /// ロード中判定フラグ
    /// </summary>
    protected bool isLoading = false;

    /// <summary>
    /// 非同期処理のキャンセル用トークンソース
    /// </summary>
    private CancellationTokenSource? _loadCts;

    /// <summary>
    /// フローティングアクションボタンの設定
    /// </summary>
    protected override void ConfigureFabs()
    {
        base.ConfigureFabs();
        ShowFab(FabType.Refresh, ReloadDataAsync, enabled: !isLoading);
    }

    /// <summary>
    /// データの再ロード処理の定義
    /// </summary>
    protected abstract Task ReloadDataAsync();

    /// <summary>
    /// 初期化処理
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        // 状態管理インスタンスの生成
        state = Deps.StateFactory.CreateGenerationState<TState>();
    }

    /// <summary>
    /// 非同期データロード処理
    /// </summary>
    protected async Task LoadDataAsync(Func<CancellationToken, Task<List<TItem>>> fetchFunc)
    {
        // 実行中の非同期処理の破棄
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = new CancellationTokenSource();
        var token = _loadCts.Token;

        // 読込開始状態の通知
        isLoading = true;
        items = null;
        await InvokeAsync(StateHasChanged);

        try
        {
            // データのフェッチ実行
            var result = await fetchFunc(token);

            // 取得データの反映と状態更新
            items = result;
            await UpdateSummarizedStatusAsync();
        }
        catch (OperationCanceledException)
        {
            // キャンセル時の例外ハンドリング
        }
        catch (Exception ex)
        {
            // エラー発生時のフォールバック処理
            items = [];
            Logic.HandleError(ex, "データの取得に失敗しました。");
        }
        finally
        {
            // 完了状態の通知
            isLoading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// 処理の開始
    /// </summary>
    protected virtual async Task GenerateAsync(TaskType taskType, string url)
    {
        state.Url = url;

        // 入力検証
        if (!Logic.ValidateForExecution(state, taskType))
        {
            return;
        }

        // 状態の生成と初期化
        var newState = Deps.StateFactory.ResetExecutionState(state);

        // ワークフローの実行
        Deps.StartWorkflowService.Start(taskType, newState);
    }

    /// <summary>
    /// ワークフロー状態変更時の通知処理
    /// </summary>
    protected override async Task OnWorkflowStateChanged(IStateUpdateCommand command)
    {
        // 同期と画面再描画
        await UpdateSummarizedStatusAsync();
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// ステータスの更新
    /// </summary>
    protected async Task UpdateSummarizedStatusAsync()
    {
        // 外部リソースからの最新状況取得
        var urls = GetUrls();
        urlMap = await Deps.HistoryService.GetUrlStatusesAsync(urls);

        // いま実行中のものをマネージャーから取得してマージ（上書き）
        var activeUrlMap = Deps.WorkflowManagerService.GetActiveUrls();
        foreach (var (url, status) in activeUrlMap)
        {
            urlMap[url] = status;
        }
    }

    /// <summary>
    /// 処理対象URL一覧の抽出
    /// </summary>
    private IEnumerable<string> GetUrls()
    {
        // 対象データの有無確認
        if (items is null || items.Count == 0)
        {
            return [];
        }

        // URL情報の射影
        return items.Select(a => a.Url);
    }

    /// <summary>
    /// リソースの解放処理
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        // 進行中の処理中断とオブジェクト破棄
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = null;

        // 基底クラスの破棄処理実行
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}