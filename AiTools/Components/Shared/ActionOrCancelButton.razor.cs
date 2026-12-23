namespace AiTools.Components.Shared;

/// <summary>
/// アクション実行と処理キャンセルのボタン切り替えコンポーネント
/// </summary>
public partial class ActionOrCancelButton
{
    /// <summary>
    /// 処理実行中またはロード中かどうかの判定フラグ
    /// </summary>
    [Parameter, EditorRequired] public bool IsProcessing { get; set; }

    /// <summary>
    /// 通常時の表示テキスト
    /// </summary>
    [Parameter, EditorRequired] public string Text { get; set; } = string.Empty;

    /// <summary>
    /// 通常時の表示アイコン
    /// </summary>
    [Parameter] public string? Icon { get; set; }

    /// <summary>
    /// 通常時のクリックイベントコールバック
    /// </summary>
    [Parameter, EditorRequired] public EventCallback<MouseEventArgs> OnClick { get; set; }

    /// <summary>
    /// キャンセル時のクリックイベントコールバック
    /// </summary>
    [Parameter, EditorRequired] public EventCallback<MouseEventArgs> OnCancel { get; set; }

    /// <summary>
    /// 通常時の非活性状態の判定フラグ
    /// </summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>
    /// 横幅いっぱいの表示設定フラグ
    /// </summary>
    [Parameter] public bool FullWidth { get; set; }

    /// <summary>
    /// ボタンの表示サイズ
    /// </summary>
    [Parameter] public Size Size { get; set; } = Size.Medium;

    /// <summary>
    /// 通常時のテーマカラー
    /// </summary>
    [Parameter] public Color Color { get; set; } = Color.Primary;

    /// <summary>
    /// カスタムスタイルクラス
    /// </summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>
    /// カスタムスタイル定義
    /// </summary>
    [Parameter] public string? Style { get; set; }
}