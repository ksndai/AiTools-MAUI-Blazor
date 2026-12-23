namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// 仮想化リスト表示用コンポーネント
/// </summary>
public partial class AppVirtualList<TItem> : IAsyncDisposable where TItem : class, IVirtualItem
{
    /// <summary>
    /// MudBlazorの仮想化コンポーネント参照
    /// </summary>
    private MudVirtualize<TItem>? _virtualize;

    /// <summary>
    /// アイテム取得用デリゲート
    /// </summary>
    [Parameter, EditorRequired]
    public ItemsProviderDelegate<TItem> ItemsProvider { get; set; } = default!;

    /// <summary>
    /// 各アイテムの表示テンプレート
    /// </summary>
    [Parameter, EditorRequired]
    public RenderFragment<TItem> ItemTemplate { get; set; } = default!;

    /// <summary>
    /// アイテムの高さ（ピクセル単位）
    /// </summary>
    [Parameter]
    public float ItemSize { get; set; } = 50.0f;

    /// <summary>
    /// リストデータの最新化処理
    /// </summary>
    protected override async Task OnWorkflowStateChanged(IStateUpdateCommand command)
    {
        await RefreshAsync();
    }

    /// <summary>
    /// リストデータの最新化処理
    /// </summary>
    public async Task RefreshAsync()
    {
        // 仮想化コントロールが有効な場合の更新実行
        if (_virtualize is not null)
        {
            await _virtualize.RefreshDataAsync();
            await InvokeAsync(StateHasChanged);
        }
    }
}