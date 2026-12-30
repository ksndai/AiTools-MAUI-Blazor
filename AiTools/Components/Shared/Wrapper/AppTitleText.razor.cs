namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// 行数制限付きタイトルテキストコンポーネント
/// </summary>
public partial class AppTitleText
{
    /// <summary>
    /// 表示対象の文字列
    /// </summary>
    [Parameter, EditorRequired]
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// テキストの表示色
    /// </summary>
    [Parameter]
    public Color Color { get; set; } = Color.Inherit;

    /// <summary>
    /// 基本となるタイポグラフィ設定
    /// </summary>
    private const Typo Typo = Typo.body1;

    /// <summary>
    /// レイアウト維持用のスタイル定義
    /// </summary>
    private static (string containerClass, string textClass) GetClass() => Typo switch
    {
        Typo.body1 => ("at-title-line2-body1", "at-line-clamp-2 fw-bold"),
        _ => ("", "")
    };
}