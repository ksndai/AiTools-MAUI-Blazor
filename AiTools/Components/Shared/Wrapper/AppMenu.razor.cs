namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// アプリケーション共通スタイルのメニューコンポーネント
/// </summary>
public partial class AppMenu
{
    /// <summary>
    /// トリガーアイコンの指定
    /// </summary>
    [Parameter] public string? Icon { get; set; } = Icons.Material.Filled.MoreVert;

    /// <summary>
    /// 操作の無効化状態
    /// </summary>
    [Parameter] public bool Disabled { get; set; } = false;

    /// <summary>
    /// 外観カスタマイズ用のCSSクラス
    /// </summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>
    /// メニュー内部に表示するコンテンツ
    /// </summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    [Parameter] public Size Size { get; set; } = Size.Medium;
}