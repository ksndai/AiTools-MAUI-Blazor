namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// 共通ボタンコンポーネントの制御
/// </summary>
public partial class AppButton
{
    /// <summary>
    /// 表示テキスト
    /// </summary>
    [Parameter] public string? Text { get; set; }

    /// <summary>
    /// ボタンの配色
    /// </summary>
    [Parameter] public Color Color { get; set; } = Color.Primary;

    /// <summary>
    /// ボタンのサイズ
    /// </summary>
    [Parameter] public Size Size { get; set; } = Size.Medium;

    /// <summary>
    /// 前方配置アイコン
    /// </summary>
    [Parameter] public string? Icon { get; set; }

    /// <summary>
    /// 全幅表示設定
    /// </summary>
    [Parameter] public bool FullWidth { get; set; }

    /// <summary>
    /// 非活性状態の設定
    /// </summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>
    /// 追加のCSSクラス
    /// </summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>
    /// 追加のスタイル
    /// </summary>
    [Parameter] public string? Style { get; set; }

    /// <summary>
    /// クリックイベントの通知
    /// </summary>
    [Parameter] public EventCallback<MouseEventArgs> OnClick { get; set; }

    /// <summary>
    /// カスタムコンテンツ
    /// </summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}