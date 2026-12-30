namespace AiTools.Components.Dialogs.Base;

/// <summary>
/// ダイアログの基本構造を提供するベースコンポーネント
/// </summary>
public partial class AppDialogBase
{
    /// <summary>
    /// ダイアログインスタンスの制御オブジェクト
    /// </summary>
    [CascadingParameter] IMudDialogInstance MudDialog { get; set; } = default!;

    /// <summary>
    /// メインコンテンツのレンダリング領域
    /// </summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// アクションエリアのカスタムレンダリング領域
    /// </summary>
    [Parameter] public RenderFragment? CustomActions { get; set; }

    /// <summary>
    /// ダイアログの横幅
    /// </summary>
    [Parameter] public string? Width { get; set; } = null;

    /// <summary>
    /// 確定ボタンの配色
    /// </summary>
    [Parameter] public Color SubmitColor { get; set; } = Color.Primary;

    /// <summary>
    /// キャンセルボタンの配色
    /// </summary>
    [Parameter] public Color CancelColor { get; set; } = Color.Primary;

    /// <summary>
    /// 確定ボタンの非活性状態
    /// </summary>
    [Parameter] public bool SubmitDisabled { get; set; } = false;

    /// <summary>
    /// 処理中の状態管理
    /// </summary>
    [Parameter] public bool IsProcessing { get; set; } = false;

    /// <summary>
    /// 閉じる操作のみの制限設定
    /// </summary>
    [Parameter] public bool IsCloseOnly { get; set; } = false;

    /// <summary>
    /// 確定操作時のコールバック
    /// </summary>
    [Parameter] public EventCallback OnSubmit { get; set; }

    /// <summary>
    /// キャンセル操作時のコールバック
    /// </summary>
    [Parameter] public EventCallback OnCancel { get; set; }

    /// <summary>
    /// 確定ボタンの表示テキスト
    /// </summary>
    [Parameter] public string SubmitText { get; set; } = "OK";

    /// <summary>
    /// 状態に応じたキャンセルテキストの取得
    /// </summary>
    private string CancelText => IsCloseOnly ? "閉じる" : "キャンセル";

    /// <summary>
    /// 確定ボタンの表示状態
    /// </summary>
    [Parameter] public bool ShowSubmitButton { get; set; } = true;

    /// <summary>
    /// キャンセルボタンの表示状態
    /// </summary>
    [Parameter] public bool ShowCancelButton { get; set; } = true;

    /// <summary>
    /// 設定に基づいたCSSスタイルの算出
    /// </summary>
    private string ComputedStyle => $"max-width: 100%; {(Width is not null ? $"width: {Width};" : "")}";

    /// <summary>
    /// 全画面表示かどうかを判定
    /// </summary>
    private bool IsFullScreen => MudDialog?.Options?.FullScreen == true;

    /// <summary>
    /// 全画面表示かどうかに応じた ContentClass の算出
    /// </summary>
    private string ComputedContentClass => IsFullScreen ? "py-1 px-1" : "py-1 px-3";

    /// <summary>
    /// 成功結果を伴うダイアログの終了処理
    /// </summary>
    public void Success(object result)
    {
        MudDialog.Close(DialogResult.Ok(result));
    }

    /// <summary>
    /// ダイアログの中断処理
    /// </summary>
    public void Cancel()
    {
        MudDialog.Cancel();
    }

    /// <summary>
    /// 確定ボタン押下時のイベントハンドリング
    /// </summary>
    private async Task HandleSubmit()
    {
        // 外部定義の有無に応じた分岐処理
        if (OnSubmit.HasDelegate)
        {
            await OnSubmit.InvokeAsync();
        }
        else
        {
            MudDialog.Close(DialogResult.Ok(true));
        }
    }

    /// <summary>
    /// キャンセルボタン押下時のイベントハンドリング
    /// </summary>
    private async Task HandleCancel()
    {
        // 外部定義の有無に応じた分岐処理
        if (OnCancel.HasDelegate)
        {
            await OnCancel.InvokeAsync();
        }
        else
        {
            MudDialog.Cancel();
        }
    }
}