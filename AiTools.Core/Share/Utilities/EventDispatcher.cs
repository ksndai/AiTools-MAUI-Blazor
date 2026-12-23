namespace AiTools.Core.Share.Utilities;

/// <summary>
/// UI スレッドへのディスパッチおよびハンドラ例外記録をプラットフォーム非依存に抽象化するディスパッチャ
/// </summary>
public static class EventDispatcher
{
    /// <summary>
    /// メインスレッド（UIスレッド）上で非同期処理を実行するデリゲート。
    /// MAUI 起動時に MainThread.InvokeOnMainThreadAsync を登録する。既定ではそのまま直接実行する。
    /// </summary>
    public static Func<Func<Task>, Task> InvokeOnMainThreadAsync { get; set; } = static action => action();

    /// <summary>
    /// イベントハンドラ実行中の例外を受け取るコールバック。
    /// MAUI 起動時に Serilog 等へ出力するハンドラを登録する。
    /// </summary>
    public static Action<Exception>? OnHandlerException { get; set; }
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
                    EventDispatcher.OnHandlerException?.Invoke(ex);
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
                    EventDispatcher.OnHandlerException?.Invoke(ex);
                }
            }
        });
    }
}
