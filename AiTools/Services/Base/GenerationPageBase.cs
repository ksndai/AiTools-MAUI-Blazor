namespace AiTools.Services.Base;

/// <summary>
/// 生成機能を持つBlazorページの共通ロジックを管理する抽象基底クラス
/// </summary>
/// <typeparam name="TState">各ページの状態管理クラス</typeparam>
public abstract class GenerationPageBase<TState> : ComponentBase, IDisposable
    where TState : GenerationStateBase, new()
{
    [Inject] protected SharedComponentLogic Logic { get; set; } = default!;
    [Inject] protected IWorkflowManagerService WorkflowManagerService { get; set; } = default!;
    [Inject] private IStateFactory StateFactory { get; set; } = default!;

    [Parameter, SupplyParameterFromQuery(Name = QueryKeys.Id)]
    public Guid? Id { get; set; }

    [Parameter, SupplyParameterFromQuery(Name = QueryKeys.Url)]
    public string? Url { get; set; }

    private WorkflowSubscription? _workflowSub;

    protected TState state = new();

    protected bool HasResult => state.HasResult();

    protected bool IsProcessing => WorkflowManagerService.HasActiveWorkflow(state.HistoryId);

    protected AppPage Page => state.Page;

    protected override void OnInitialized()
    {
        _workflowSub = new(
            WorkflowManagerService,
            onRunning: () => InvokeAsync(StateHasChanged),
            onData: OnWorkflowDataUpdatedAsync);
    }

    public virtual void Dispose()
    {
        _workflowSub?.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task OnWorkflowDataUpdatedAsync(Guid updatedId)
    {
        if (state.HistoryId != updatedId)
        {
            return;
        }

        state = await StateFactory.CreateStateFromHistoryAsync<TState>(updatedId);
        await InvokeAsync(StateHasChanged);
    }

    protected override async Task OnParametersSetAsync()
    {
        // ページ遷移中の不正な実行防止
        if (!Logic.IsOnPage(Page))
        {
            return;
        }

        try
        {
            await InitializeState();
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, "データの読み込みに失敗しました。");
        }
    }

    private async Task InitializeState()
    {
        state = StateFactory.CreateGenerationState<TState>();

        if (!string.IsNullOrEmpty(Url))
        {
            state.Url = Url;
            state.NormalizeUrl();
            return;
        }

        if (Id.HasValue)
        {
            state = await StateFactory.CreateStateFromHistoryAsync<TState>(Id.Value);
            return;
        }
    }

    public async Task HandleUrlChanged(string newUrl)
    {
        state = StateFactory.ResetExecutionState(state);
        state.Url = newUrl.Trim();
        state.NormalizeUrl();
        await InvokeAsync(StateHasChanged);
    }

    public async Task CreateNewPage()
    {
        AppLog.Debug($"ページ状態を新しくしました。: {Page}");
        state = StateFactory.CreateGenerationState<TState>();

        Logic.NavigateTo(Page, new(state.HistoryId, ReplaceHistory: true));
        await InvokeAsync(StateHasChanged);
    }

    protected void HandleCurrentHistoryDeleted()
    {
        // 削除成功時はURLを維持して新規ページを開く
        Logic.NavigateTo(Page, new(Url: state.Url, ReplaceHistory: true));
    }
}