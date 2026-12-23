namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// 統一デザインを適用するチップセットコンポーネント
/// </summary>
public partial class AppChipSet<T>
{
    /// <summary>
    /// 選択値
    /// </summary>
    [Parameter] public T? SelectedValue { get; set; }

    /// <summary>
    /// 値変更時の通知処理
    /// </summary>
    [Parameter] public EventCallback<T?> SelectedValueChanged { get; set; }

    /// <summary>
    /// 追加のスタイル定義
    /// </summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>
    /// 子要素のコンテンツ
    /// </summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// 適用されるCSSクラスの算出
    /// </summary>
    private string ComputedClass => $"justify-center d-flex flex-wrap {Class}";
}