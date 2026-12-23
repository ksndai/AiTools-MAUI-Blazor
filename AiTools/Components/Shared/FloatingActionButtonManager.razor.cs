namespace AiTools.Components.Shared;

/// <summary>
/// フローティングアクションボタンの表示制御
/// </summary>
public partial class FloatingActionButtonManager
{
    /// <summary>
    /// 下端からの表示位置
    /// </summary>
    private int BottomPosition => FabManagerService.BottomPosition;

    /// <summary>
    /// コンポーネントの重なり順
    /// </summary>
    private static int ZIndex => LayoutConstants.FloatingActionButtonZIndex;

    /// <summary>
    /// インスタンスの初期化
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        FabManagerService.OnChange += OnFabConfigurationChanged;
    }

    /// <summary>
    /// 管理サービスの状態変更に伴う再描画
    /// </summary>
    private async Task OnFabConfigurationChanged()
    {
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// リソースの解放
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        FabManagerService.OnChange -= OnFabConfigurationChanged;
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}