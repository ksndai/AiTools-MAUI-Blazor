namespace AiTools.Components.Shared;

/// <summary>
/// フィード項目のカード表示コンポーネント
/// </summary>
public partial class FeedItemCard
{
    /// <summary>
    /// 項目クリック時のイベントハンドラ
    /// </summary>
    [Parameter] public EventCallback OnItemClick { get; set; }

    /// <summary>
    /// 子要素のコンテンツ
    /// </summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}