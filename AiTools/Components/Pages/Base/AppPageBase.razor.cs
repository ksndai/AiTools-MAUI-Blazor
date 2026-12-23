namespace AiTools.Components.Pages.Base;

public partial class AppPageBase
{
    /// <summary>
    /// ページの機能情報（タイトルやアイコンに使用）
    /// </summary>
    [Parameter] public FeatureInfo? Feature { get; set; }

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
}