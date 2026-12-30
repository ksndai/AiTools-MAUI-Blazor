namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// アプリケーション共通スタイルの通知・警告表示用コンポーネント
/// </summary>
public partial class AppAlert
{
    /// <summary>
    /// アラートの重要度設定
    /// </summary>
    [Parameter] public Severity Severity { get; set; } = Severity.Info;

    /// <summary>
    /// レイアウト制御用の追加CSSクラス
    /// </summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>
    /// 表示対象のメッセージ文字列
    /// </summary>
    [Parameter, EditorRequired] public string Text { get; set; } = string.Empty;
}