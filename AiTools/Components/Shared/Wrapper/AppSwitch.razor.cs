namespace AiTools.Components.Shared.Wrapper;

/// <summary>
/// アプリケーション全体で統一されたデザインのスイッチコンポーネント
/// </summary>
public partial class AppSwitch
{
    /// <summary>
    /// スイッチのON/OFF状態
    /// </summary>
    [Parameter] public bool Value { get; set; }

    /// <summary>
    /// 状態変更時のコールバック（双方向バインディング用）
    /// </summary>
    [Parameter] public EventCallback<bool> ValueChanged { get; set; }

    /// <summary>
    /// 表示ラベル
    /// </summary>
    [Parameter] public string? Label { get; set; }

    /// <summary>
    /// 無効状態フラグ
    /// </summary>
    [Parameter] public bool Disabled { get; set; } = false;

    /// <summary>
    /// 読み取り専用状態フラグ
    /// </summary>
    [Parameter] public bool ReadOnly { get; set; } = false;

    /// <summary>
    /// サイズ
    /// </summary>
    [Parameter] public Size Size { get; set; } = Size.Medium;
}