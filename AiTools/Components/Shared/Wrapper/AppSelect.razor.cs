namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// アプリケーション共通のスタイルと設定を適用したセレクトボックスコンポーネント
/// </summary>
public partial class AppSelect<T>
{
    /// <summary>
    /// 選択値
    /// </summary>
    [Parameter] public T Value { get; set; } = default!;

    /// <summary>
    /// 値変更時のコールバック（双方向バインディング用）
    /// </summary>
    [Parameter] public EventCallback<T> ValueChanged { get; set; }

    /// <summary>
    /// 表示ラベル
    /// </summary>
    [Parameter] public string? Label { get; set; }

    /// <summary>
    /// ヘルプテキスト
    /// </summary>
    [Parameter] public string? HelperText { get; set; }

    /// <summary>
    /// 非活性状態
    /// </summary>
    [Parameter] public bool Disabled { get; set; } = false;

    /// <summary>
    /// 追加のCSSクラス
    /// </summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>
    /// 追加のスタイル
    /// </summary>
    [Parameter] public string? Style { get; set; }

    /// <summary>
    /// 選択肢（MudSelectItem 等）の子コンテンツ
    /// </summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// バリデーション用のモデルプロパティを指定するための式木
    /// </summary>
    [Parameter] public Expression<Func<T>>? For { get; set; }

    /// <summary>
    /// 表示ラベルの決定ロジック
    /// </summary>
    private string? EffectiveLabel => !string.IsNullOrEmpty(Label)
        ? Label
        : PropertyDisplayHelper.GetDisplayName(For);

    [Parameter] public string? ErrorText { get; set; }

    /// <summary>
    /// MudBlazor の Validation パイプラインにエラーメッセージを注入する
    /// </summary>
    private object? CombinedValidation => !string.IsNullOrEmpty(ErrorText)
        ? new Func<T, string?>(_ => ErrorText)
        : null;

    /// <summary>
    /// 内部での値変更イベントハンドリング
    /// </summary>
    private async Task OnInternalValueChanged(T newValue)
    {
        Value = newValue;

        if (ValueChanged.HasDelegate)
        {
            await ValueChanged.InvokeAsync(newValue);
        }
    }
}