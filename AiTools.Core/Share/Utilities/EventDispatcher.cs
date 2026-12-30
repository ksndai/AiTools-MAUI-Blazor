namespace AiTools.Core.Share.Utilities;

/// <summary>
/// UI スレッドへのディスパッチをプラットフォーム非依存に抽象化するディスパッチャ
/// </summary>
public static class EventDispatcher
{
    /// <summary>
    /// メインスレッド（UIスレッド）上で非同期処理を実行するデリゲート。
    /// MAUI 起動時に MainThread.InvokeOnMainThreadAsync を登録する。既定ではそのまま直接実行する。
    /// </summary>
    public static Func<Func<Task>, Task> InvokeOnMainThreadAsync { get; set; } = static action => action();
}

/// <summary>
/// 非同期イベント実行の拡張機能
/// </summary>
public static class EventExtensions
{
    /// <summary>
    /// パラメータなし非同期イベントの逐次実行
    /// </summary>
    public static async Task InvokeEventSafelyAsync(this Func<Task>? handlers)
    {
        // ハンドラ不在時の処理中断
        if (handlers is null)
        {
            return;
        }

        await EventDispatcher.InvokeOnMainThreadAsync(async () =>
        {
            // 実行リストの取得
            var delegates = handlers.GetInvocationList().Cast<Func<Task>>();

            // 各ハンドラの非同期実行
            foreach (var handler in delegates)
            {
                try
                {
                    await handler();
                }
                catch (Exception ex)
                {
                    AppLog.Error(ex, "イベントハンドラの実行中にエラーが発生しました。");
                }
            }
        });
    }

    /// <summary>
    /// パラメータあり非同期イベントの逐次実行
    /// </summary>
    public static async Task InvokeEventSafelyAsync<T>(this Func<T, Task>? handlers, T args)
    {
        // ハンドラ不在時の処理中断
        if (handlers is null)
        {
            return;
        }

        await EventDispatcher.InvokeOnMainThreadAsync(async () =>
        {
            // 実行リストの取得
            var delegates = handlers.GetInvocationList().Cast<Func<T, Task>>();

            // 各ハンドラの非同期実行
            foreach (var handler in delegates)
            {
                try
                {
                    await handler(args);
                }
                catch (Exception ex)
                {
                    AppLog.Error(ex, "イベントハンドラの実行中にエラーが発生しました。");
                }
            }
        });
    }
}
