namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// アプリケーション共通のスタイルを適用する外枠コンポーネント
/// </summary>
public partial class AppPaper
{
    /// <summary>
    /// コンポーネント内部に表示するコンテンツ
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; } = null;

    /// <summary>
    /// 外部から指定されるCSSクラス
    /// </summary>
    [Parameter]
    public string? Class { get; set; } = null;

    /// <summary>
    /// 外部から指定されるインラインスタイル
    /// </summary>
    [Parameter]
    public string? Style { get; set; } = null;

    /// <summary>
    /// ホバー時の視覚効果の有効状態
    /// </summary>
    [Parameter]
    public bool Hover { get; set; } = false;

    /// <summary>
    /// クリック時の処理
    /// </summary>
    [Parameter]
    public EventCallback OnClick { get; set; }
}