namespace AiTools.Services;

/// <summary>
/// 画面サイズ、実行状態、ハードウェア制御などのUI状態管理インターフェース
/// </summary>
public interface IUiStateService
{
    /// <summary>
    /// 現在の画面ブレークポイントの保持
    /// </summary>
    Breakpoint CurrentBreakpoint { get; }

    /// <summary>
    /// アプリのバックグラウンド実行状態の判定
    /// </summary>
    bool IsInBackground { get; }

    /// <summary>
    /// 通知権限の確認済みフラグの管理
    /// </summary>
    bool IsCheckedNotificationsPermission { get; set; }

    /// <summary>
    /// 画面サイズ変更時の通知イベント
    /// </summary>
    event Func<Task>? OnBreakpointChanged;

    /// <summary>
    /// 実行状態変更時の通知イベント
    /// </summary>
    event Func<bool, Task>? OnBackgroundStateChanged;

    /// <summary>
    /// ハードウェア戻るボタン押下時の通知イベント
    /// </summary>
    event Func<Task>? OnBackButtonPressed;

    /// <summary>
    /// 画面ブレークポイントの更新処理
    /// </summary>
    Task UpdateBreakpoint(Breakpoint newBreakpoint);

    /// <summary>
    /// バックグラウンド状態の設定処理
    /// </summary>
    Task SetInBackground(bool isInBackground);

    /// <summary>
    /// 戻るボタン押下イベントの通知実行
    /// </summary>
    Task NotifyBackButtonPressed();
}

/// <summary>
/// アプリケーション全体のUI状態およびシステムイベントの管理サービス
/// </summary>
public class UiStateService : IUiStateService
{
    /// <summary>
    /// 現在の画面ブレークポイント
    /// </summary>
    public Breakpoint CurrentBreakpoint { get; private set; } = Breakpoint.None;

    /// <summary>
    /// バックグラウンド実行状態のフラグ
    /// </summary>
    public bool IsInBackground { get; private set; }

    /// <summary>
    /// 通知権限確認状態の保持
    /// </summary>
    public bool IsCheckedNotificationsPermission { get; set; } = false;

    /// <summary>
    /// サイズ変更通知イベント
    /// </summary>
    public event Func<Task>? OnBreakpointChanged;

    /// <summary>
    /// 実行状態変更通知イベント
    /// </summary>
    public event Func<bool, Task>? OnBackgroundStateChanged;

    /// <summary>
    /// 戻る操作通知イベント
    /// </summary>
    public event Func<Task>? OnBackButtonPressed;

    /// <summary>
    /// 画面サイズ変更に伴う状態更新と通知の実行
    /// </summary>
    public async Task UpdateBreakpoint(Breakpoint newBreakpoint)
    {
        // 変更有無の判定と通知処理
        if (CurrentBreakpoint != newBreakpoint)
        {
            CurrentBreakpoint = newBreakpoint;
            await OnBreakpointChanged.InvokeEventSafelyAsync();
        }
    }

    /// <summary>
    /// 実行コンテキストの状態設定と変更通知の実行
    /// </summary>
    public async Task SetInBackground(bool isInBackground)
    {
        // 状態の変化に応じた通知処理
        if (IsInBackground != isInBackground)
        {
            IsInBackground = isInBackground;
            await OnBackgroundStateChanged.InvokeEventSafelyAsync(isInBackground);
        }
    }

    /// <summary>
    /// 戻るボタン押下通知の伝播
    /// </summary>
    public async Task NotifyBackButtonPressed()
    {
        // 登録済みハンドラの呼び出し
        await OnBackButtonPressed.InvokeEventSafelyAsync();
    }
}