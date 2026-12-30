namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// 仮想化リスト表示用の汎用ラッパーコンポーネント
/// </summary>
public partial class AppVirtualList<TItem> where TItem : class, IVirtualItem
{
    private MudVirtualize<TItem>? _virtualize;

    [Parameter, EditorRequired]
    public ItemsProviderDelegate<TItem> ItemsProvider { get; set; } = default!;

    [Parameter, EditorRequired]
    public RenderFragment<TItem> ItemTemplate { get; set; } = default!;

    [Parameter]
    public float ItemSize { get; set; } = 50.0f;

    public Task RefreshAsync()
    {
        if (_virtualize is null)
        {
            return Task.CompletedTask;
        }

        return InvokeAsync(async () =>
        {
            await _virtualize.RefreshDataAsync();
            StateHasChanged();
        });
    }
}
