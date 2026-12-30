namespace AiTools.Components.Pages.Base;

public partial class AppPageBase
{
    [Parameter, EditorRequired] public AppPage Page { get; set; }

    private FeatureInfo? Feature => FeatureService.GetFeatureInfo(Page);

    /// <summary>
    /// 処理中フラグ（LoadingOverlayに連動）
    /// </summary>
    [Parameter] public bool IsProcessing { get; set; }

    /// <summary>
    /// コンテナの最大幅（デフォルトはMedium）
    /// </summary>
    [Parameter] public MaxWidth MaxWidth { get; set; } = MaxWidth.Medium;

    /// <summary>
    /// ヘッダーの右側に表示するアクションボタンなど
    /// </summary>
    [Parameter] public RenderFragment? HeaderActions { get; set; }

    /// <summary>
    /// ページのメインコンテンツ
    /// </summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// 更新FAB押下時のコールバック（未指定時は非表示）
    /// </summary>
    [Parameter] public EventCallback OnRefresh { get; set; }

    /// <summary>
    /// 保存FAB押下時のコールバック（未指定時は非表示）
    /// </summary>
    [Parameter] public EventCallback OnSave { get; set; }

    private const int FabSpacerHeight = LayoutConstants.FloatingActionButtonHeight
        + LayoutConstants.FloatingActionButtonMargin
        + LayoutConstants.BottomSafeAreaHeight;
}