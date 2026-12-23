namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// アプリケーション共通のスタイルを適用した数値入力コンポーネント
/// </summary>
public partial class AppNumericField
{
    /// <summary>
    /// 入力値
    /// </summary>
    [Parameter] public int Value { get; set; }

    /// <summary>
    /// 値変更時のコールバック
    /// </summary>
    [Parameter] public EventCallback<int> ValueChanged { get; set; }

    /// <summary>
    /// 表示ラベル
    /// </summary>
    [Parameter] public string? Label { get; set; }

    /// <summary>
    /// ヘルプテキスト
    /// </summary>
    [Parameter] public string? HelperText { get; set; }

    /// <summary>
    /// 最小値
    /// </summary>
    [Parameter] public int Min { get; set; } = 0;

    /// <summary>
    /// 最大値
    /// </summary>
    [Parameter] public int Max { get; set; } = int.MaxValue;

    /// <summary>
    /// 増減のステップ幅
    /// </summary>
    [Parameter] public int Step { get; set; } = 1;

    /// <summary>
    /// 末尾に表示する単位
    /// </summary>
    [Parameter] public string? AdornmentText { get; set; } = null;

    /// <summary>
    /// 非活性状態
    /// </summary>
    [Parameter] public bool Disabled { get; set; } = false;

    /// <summary>
    /// 読み取り専用状態
    /// </summary>
    [Parameter] public bool ReadOnly { get; set; } = false;

    /// <summary>
    /// 追加のCSSクラス
    /// </summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>
    /// 追加のスタイル
    /// </summary>
    [Parameter] public string? Style { get; set; }

    /// <summary>
    /// バリデーションおよび表示名抽出用の式木
    /// </summary>
    [Parameter] public Expression<Func<int>>? For { get; set; }

    /// <summary>
    /// 実効ラベル
    /// </summary>
    private string? EffectiveLabel => !string.IsNullOrEmpty(Label)
        ? Label
        : PropertyDisplayHelper.GetDisplayName(For);

    /// <summary>
    /// 相関エラーメッセージ
    /// </summary>
    [Parameter] public string? ErrorText { get; set; }

    /// <summary>
    /// MudBlazor の Validation パイプラインにエラーメッセージを注入する
    /// </summary>
    private object? CombinedValidation => !string.IsNullOrEmpty(ErrorText)
        ? new Func<int, string?>(_ => ErrorText)
        : null;

    /// <summary>
    /// コンポーネント内部での値変更イベントのハンドリング
    /// </summary>
    private async Task OnInternalValueChanged(int newValue)
    {
        // 内部プロパティの更新
        Value = newValue;

        // 外部への変更通知処理
        if (ValueChanged.HasDelegate)
        {
            await ValueChanged.InvokeAsync(newValue);
        }
    }
}