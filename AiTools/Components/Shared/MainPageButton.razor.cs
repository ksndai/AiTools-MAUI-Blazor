namespace AiTools.Components.Shared;

/// <summary>
/// メインページ遷移ボタンの制御
/// </summary>
public partial class MainPageButton
{
    /// <summary>
    /// 追加のCSSクラス
    /// </summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>
    /// 遷移先ページの情報
    /// </summary>
    [Parameter] public AppPage Page { get; set; }

    /// <summary>
    /// カスタムコンテンツ
    /// </summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// ボタンクリック時の遷移処理
    /// </summary>
    private void OnClick(AppPage page)
    {
        // 指定ページへの画面遷移
        Logic.NavigateTo(page);
    }
}