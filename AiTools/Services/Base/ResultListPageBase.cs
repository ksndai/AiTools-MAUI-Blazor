namespace AiTools.Services.Base;

/// <summary>
/// 一覧画面の基底クラス
/// </summary>
public abstract class ResultListPageBase<TItem> : ComponentBase, IDisposable where TItem : class, IVirtualItem
{
    [Inject] protected SharedComponentLogic Logic { get; set; } = default!;
    [Inject] protected IWorkflowManagerService WorkflowManagerService { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;

    [Parameter, SupplyParameterFromQuery(Name = QueryKeys.Id)]
    public Guid? Id { get; set; }

    private WorkflowSubscription? _workflowSub;

    protected abstract AppPage Page { get; }

    protected AppVirtualList<TItem>? _virtualizeComponent;

    protected AppPage? SelectedPageFilter { get; set; } = null;

    protected virtual async Task OnFilterChangedAsync(AppPage? filter)
    {
        SelectedPageFilter = filter;
        await RefreshAsync();
    }

    protected abstract ValueTask<ItemsProviderResult<TItem>> LoadItemsProvider(ItemsProviderRequest request);

    protected async Task RefreshAsync()
    {
        if (_virtualizeComponent is not null)
        {
            await _virtualizeComponent.RefreshAsync();
        }
    }

    protected override void OnInitialized()
    {
        _workflowSub = new(
            WorkflowManagerService,
            onRunning: () => InvokeAsync(StateHasChanged),
            onData: _ => RefreshAsync());
    }

    public virtual void Dispose()
    {
        _workflowSub?.Dispose();
        GC.SuppressFinalize(this);
    }

    protected override async Task OnParametersSetAsync()
    {
        // ページ遷移中の不正な実行防止
        if (!Logic.IsOnPage(Page))
        {
            return;
        }

        await RefreshAsync();
    }

    protected async Task ClearFilter()
    {
        Id = null;
        SelectedPageFilter = null;
        Logic.NavigateTo(Page, new(ReplaceHistory: true));
        await RefreshAsync();
    }

    protected async Task ExecuteDeleteActionAsync(
        string dialogTitle,
        string message,
        string detailText,
        string submitText,
        Func<Task> deleteAction,
        string errorMessage)
    {
        if (!await DialogService.ShowConfirmAsync(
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
            await deleteAction();
        }
        catch (Exception ex)
        {
            Logic.HandleError(ex, errorMessage);
        }
        finally
        {
            await RefreshAsync();
        }
    }
}
