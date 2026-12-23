namespace AiTools.Services.Base;

/// <summary>
/// 生成機能を持つBlazorページの共通ロジックを管理する抽象基底クラス
/// </summary>
/// <typeparam name="TState">各ページの状態管理クラス</typeparam>
public abstract class GenerationPageBase<TState> : PageBase
    where TState : class, IGenerationState, new()
{
    /// <summary>
    /// クエリパラメータ経由で渡されるURL
    /// </summary>
    [Parameter]
    [SupplyParameterFromQuery(Name = QueryKeys.Url)]
    public string? Url { get; set; }

    /// <summary>
    /// ページ個別の状態管理インスタンス
    /// </summary>
    protected TState state = new();

    /// <summary>
    /// 処理結果あり
    /// </summary>
    protected bool HasResult => state.HasResult();

    /// <summary>
    /// 処理実行中フラグの判定
    /// </summary>
    protected bool IsProcessing => Logic.HasActiveWorkflow(state.HistoryId);

    /// <summary>
    /// 現在のページ種別の取得
    /// </summary>
    protected override AppPage Page => state.Page;

    /// <summary>
    /// パラメータ変更時における初期化処理の実行
    /// </summary>
    protected override async Task OnPageParametersSetAsync()
    {
        try
        {
            // 内部状態の初期化
            await InitializeState();
            // UIの再描画要求
            await InvokeAsync(StateHasChanged);
        }
        catch (Exception ex)
        {
            // エラーハンドリングの実行
            Logic.HandleError(ex, "データの読み込みに失敗しました。");
        }
    }

    /// <summary>
    /// 入力パラメータに基づく状態変数の初期化
    /// </summary>
    private async Task InitializeState()
    {
        // 内部状態の新規作成
        state = Deps.StateFactory.CreateGenerationState<TState>();

        // URL指定時
        if (!string.IsNullOrEmpty(Url))
        {
            state.Url = Url;
            state.NormalizeUrl();
            return;
        }

        // ID指定時におけるデータの復元処理
        if (Id.HasValue)
        {
            // 実行中の状態または履歴からのデータ取得
            var processingState = Deps.WorkflowStateService.Get<TState>(Id.Value);
            state = processingState ?? await Deps.StateFactory.CreateStateFromHistoryAsync<TState>(Id.Value);
            return;
        }
    }

    /// <summary>
    /// URL入力変更時の処理
    /// </summary>
    public async Task HandleUrlChanged(string newUrl)
    {
        // 入力値の変更と結果のリセット
        state = Deps.StateFactory.ResetExecutionState(state);
        state.Url = newUrl.Trim();
        state.NormalizeUrl();
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// ページ状態の新規作成
    /// </summary>
    public async Task CreateNewPage()
    {
        // ログ出力と初期化
        Logger.LogDebug("ページ状態を新しくしました。: {Page}", Page);
        state = Deps.StateFactory.CreateGenerationState<TState>();

        // URLの更新と再描画
        Logic.NavigateTo(Page, new(state.HistoryId, ReplaceHistory: true));
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// 現在開いている履歴の削除完了後の画面遷移処理
    /// </summary>
    protected async Task HandleCurrentHistoryDeletedAsync()
    {
        // 削除成功時はURLを維持して新規ページを開く
        Logic.NavigateTo(Page, new(Url: state.Url, ReplaceHistory: true));
    }

    /// <summary>
    /// ワークフロー状態変更時における同期処理
    /// </summary>
    protected override async Task OnWorkflowStateChanged(IStateUpdateCommand c)
    {
        // 対象データの更新と再描画
        if (c.Key.Id == state.HistoryId)
        {
            // 状態変更の適用
            await c.TryApply(state);
            await InvokeAsync(StateHasChanged);
        }
    }
}