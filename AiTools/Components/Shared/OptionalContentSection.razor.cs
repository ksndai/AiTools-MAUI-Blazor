namespace AiTools.Components.Shared;

public partial class OptionalContentSection
{
    /// <summary>
    /// セクションのタイトル（ボタンやロード中の文言に使用）
    /// </summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>
    /// コンテンツが存在するかどうか
    /// </summary>
    [Parameter, EditorRequired] public bool HasContent { get; set; }

    /// <summary>
    /// 現在処理中かどうか
    /// </summary>
    [Parameter, EditorRequired] public bool IsProcessing { get; set; }

    /// <summary>
    /// 生成ボタンを無効化するかどうか
    /// </summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>
    /// 生成ボタンのアイコン
    /// </summary>
    [Parameter] public string Icon { get; set; } = Icons.Material.Filled.Add;

    /// <summary>
    /// 生成ボタンクリック時のコールバック
    /// </summary>
    [Parameter] public EventCallback OnGenerate { get; set; }

    /// <summary>
    /// キャンセルボタンクリック時のコールバック
    /// </summary>
    [Parameter] public EventCallback OnCancel { get; set; }

    /// <summary>
    /// コンテンツ部分のレンダリングフラグメント
    /// </summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// アクションボタン部分のレンダリングフラグメント
    /// </summary>
    [Parameter] public RenderFragment? Actions { get; set; }
}