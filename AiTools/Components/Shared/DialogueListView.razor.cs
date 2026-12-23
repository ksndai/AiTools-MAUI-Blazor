namespace AiTools.Components.Shared;

/// <summary>
/// 対話履歴のリスト表示を制御するコンポーネント
/// </summary>
public partial class DialogueListView
{
    /// <summary>
    /// 表示対象の対話アイテムコレクション
    /// </summary>
    [Parameter, EditorRequired]
    public List<DialogueEntry> Items { get; set; } = [];

    /// <summary>
    /// コンポーネントに適用するCSSクラス文字列
    /// </summary>
    [Parameter]
    public string Class { get; set; } = "";
}