namespace AiTools.Components.Pages.Base;

/// <summary>
/// ページ上部ヘッダーコンポーネントの制御
/// </summary>
public partial class PageHeader
{
    /// <summary>
    /// 表示対象の機能定義情報
    /// </summary>
    [Parameter]
    public FeatureInfo? Feature { get; set; }
}