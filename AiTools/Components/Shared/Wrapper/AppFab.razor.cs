namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// フローティングアクションボタンの共通ラップコンポーネント
/// </summary>
public partial class AppFab
{
    /// <summary>
    /// 表示するアイコンの定義
    /// </summary>
    [Parameter]
    public string Icon { get; set; } = string.Empty;

    /// <summary>
    /// ボタンに表示するテキストラベル
    /// </summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>
    /// コンポーネントのテーマカラー
    /// </summary>
    [Parameter]
    public Color Color { get; set; } = Color.Primary;

    /// <summary>
    /// クリック時のイベントハンドラ
    /// </summary>
    [Parameter]
    public EventCallback<MouseEventArgs> OnClick { get; set; }

    /// <summary>
    /// 拡張スタイルのクラス指定
    /// </summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// インラインスタイルの直接指定
    /// </summary>
    [Parameter]
    public string? Style { get; set; }

    /// <summary>
    /// ボタンの有効/無効状態
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; }
}