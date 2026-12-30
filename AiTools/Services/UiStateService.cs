namespace AiTools.Services;

/// <summary>
/// 実行状態、ハードウェア制御などのUI状態管理インターフェース
/// </summary>
public interface IUiStateService
{
    /// <summary>
    /// アプリのバックグラウンド実行状態の判定
    /// </summary>
    bool IsInBackground { get; }

    /// <summary>
    /// 通知権限の確認済みフラグの管理
    /// </summary>
    bool IsCheckedNotificationsPermission { get; set; }

    /// <summary>
    /// 実行状態変更時の通知イベント
    /// </summary>
    event Func<bool, Task>? OnBackgroundStateChanged;

    /// <summary>
    /// ハードウェア戻るボタン押下時の通知イベント
    /// </summary>
    event Func<Task>? OnBackButtonPressed;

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
    /// バックグラウンド実行状態のフラグ
    /// </summary>
    public bool IsInBackground { get; private set; }

    /// <summary>
    /// 通知権限確認状態の保持
    /// </summary>
    public bool IsCheckedNotificationsPermission { get; set; } = false;

    /// <summary>
    /// 実行状態通知イベント
    /// </summary>
    public event Func<bool, Task>? OnBackgroundStateChanged;

    /// <summary>
    /// 戻る操作通知イベント
    /// </summary>
    public event Func<Task>? OnBackButtonPressed;

    /// <summary>
    /// 実行コンテキストの状態設定と変更通知の実行
    /// </summary>
    public async Task SetInBackground(bool isInBackground)
    {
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
        await OnBackButtonPressed.InvokeEventSafelyAsync();
    }
}
