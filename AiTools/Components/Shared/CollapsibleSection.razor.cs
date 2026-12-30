namespace AiTools.Components.Shared;

/// <summary>
/// 折りたたみ可能なセクションコンポーネント
/// </summary>
public partial class CollapsibleSection
{
    /// <summary>
    /// セクションのタイトル
    /// </summary>
    [Parameter, EditorRequired] public string Title { get; set; } = string.Empty;

    /// <summary>
    /// タイトル横に表示するアイコン
    /// </summary>
    [Parameter] public string? Icon { get; set; }

    /// <summary>
    /// 表示するテキストコンテンツ（Markdownレンダリング）
    /// </summary>
    [Parameter] public string? Content { get; set; }

    /// <summary>
    /// 子コンポーネントのコンテンツ
    /// </summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// ヘッダー右側に配置するアクションボタングループ
    /// </summary>
    [Parameter] public RenderFragment? HeaderActions { get; set; }

    /// <summary>
    /// セクションの展開状態
    /// </summary>
    [Parameter] public bool Expanded { get; set; } = false;
}