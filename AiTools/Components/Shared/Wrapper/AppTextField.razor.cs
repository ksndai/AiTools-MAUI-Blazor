namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// アプリケーション共通のスタイルと設定を適用したテキスト入力コンポーネント
/// </summary>
public partial class AppTextField
{
    /// <summary>
    /// 入力値
    /// </summary>
    [Parameter] public string Value { get; set; } = "";

    /// <summary>
    /// 値変更時のコールバック
    /// </summary>
    [Parameter] public EventCallback<string> ValueChanged { get; set; }

    /// <summary>
    /// 表示ラベル
    /// </summary>
    [Parameter] public string? Label { get; set; }

    /// <summary>
    /// プレースホルダー
    /// </summary>
    [Parameter] public string? Placeholder { get; set; }

    /// <summary>
    /// ヘルプテキスト
    /// </summary>
    [Parameter] public string? HelperText { get; set; }

    /// <summary>
    /// 基本行数
    /// </summary>
    [Parameter] public int Lines { get; set; } = 1;

    /// <summary>
    /// 行数の決定方法
    /// </summary>
    [Parameter]public InputSizing InputSizing { get; set; } = InputSizing.Fixed;

    /// <summary>
    /// 装飾アイコンの識別子
    /// </summary>
    [Parameter] public string? AdornmentIcon { get; set; } = null;

    /// <summary>
    /// 非活性状態
    /// </summary>
    [Parameter] public bool Disabled { get; set; } = false;

    /// <summary>
    /// 読み取り専用状態
    /// </summary>
    [Parameter] public bool ReadOnly { get; set; } = false;

    /// <summary>
    /// クリアボタン表示
    /// </summary>
    [Parameter] public bool Clearable { get; set; } = true;
    
    /// <summary>
    /// HTML入力タイプ
    /// </summary>
    [Parameter] public InputType InputType { get; set; } = InputType.Text;

    /// <summary>
    /// アイコンクリック時のイベント
    /// </summary>
    [Parameter] public EventCallback OnAdornmentClick { get; set; }

    /// <summary>
    /// エンターキー押下時のイベント
    /// </summary>
    [Parameter] public EventCallback OnEnter { get; set; }

    /// <summary>
    /// 追加のCSSクラス
    /// </summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>
    /// 追加のインラインスタイル
    /// </summary>
    [Parameter] public string? Style { get; set; }

    /// <summary>
    /// 適用するスタイル
    /// </summary>
    private string ComputedStyle => 
        $"{Style}; {(InputType == InputType.Password ? "-webkit-text-security: disc;" : "")}";

    /// <summary>
    /// 適用する入力タイプ
    /// パスワードオートフィルを回避するために内部では通常のテキストとして設定する
    /// </summary>
    private InputType ComputedInputType => InputType == InputType.Password ? InputType.Text : InputType;

    /// <summary>
    /// バリデーション用のモデルプロパティを指定するための式木
    /// </summary>
    [Parameter] public Expression<Func<string>>? For { get; set; }

    /// <summary>
    /// 表示ラベルの決定処理
    /// </summary>
    private string? EffectiveLabel => !string.IsNullOrEmpty(Label)
        ? Label
        : PropertyDisplayHelper.GetDisplayName(For);

    [Parameter] public string? ErrorText { get; set; }

    /// <summary>
    /// MudBlazor の Validation パイプラインにエラーメッセージを注入する
    /// </summary>
    private object? CombinedValidation => !string.IsNullOrEmpty(ErrorText)
        ? new Func<string?, string?>(_ => ErrorText)
        : null;

    /// <summary>
    /// キー入力時の判定処理
    /// </summary>
    private async Task HandleInternalKeyDown(KeyboardEventArgs e)
    {
        // コンポーネントの状態確認
        if (Disabled || ReadOnly)
        {
            return;
        }

        // 特定キー押下時の通知処理
        if (e.Key == "Enter" && Lines == 1)
        {
            if (OnEnter.HasDelegate)
            {
                await OnEnter.InvokeAsync();
            }
        }
    }

    /// <summary>
    /// 装飾アイコンのクリック処理
    /// </summary>
    private async Task HandleAdornmentClick(MouseEventArgs e)
    {
        // コンポーネントの状態確認
        if (Disabled || ReadOnly)
        {
            return;
        }

        // 割り当てられたイベントの実行
        if (OnAdornmentClick.HasDelegate)
        {
            await OnAdornmentClick.InvokeAsync();
        }
        else if (OnEnter.HasDelegate)
        {
            await OnEnter.InvokeAsync();
        }
    }

    /// <summary>
    /// 値の変更通知処理
    /// </summary>
    private async Task HandleValueChanged(string newValue)
    {
        // 内部状態の更新と外部への通知
        Value = newValue;
        await ValueChanged.InvokeAsync(newValue);
    }
}