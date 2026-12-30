namespace AiTools.Services;

/// <summary>
/// アプリケーション終了時のクリーンアップ処理を提供するインターフェース
/// </summary>
public interface IAppShutdownService
{
    /// <summary>
    /// アプリケーション終了に伴うリソースの解放とシャットダウン処理（同期・タイムアウト付き待機）
    /// </summary>
    void Shutdown();
}

/// <summary>
/// アプリケーション終了時のクリーンアップ処理の実装
/// </summary>
public class AppShutdownService(
    IAudioPlaybackService audioPlayback,
    IDatabaseLockService dbLock,
    IDbContextFactory<AppDbContext> dbFactory) : IAppShutdownService
{
    /// <summary>
    /// DBシャットダウン完了の待機時間
    /// </summary>
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(3);

    private bool _shutdownStarted;

    /// <summary>
    /// メインスレッドでデッドロックを起こさずに終了処理を行う同期シャットダウン処理
    /// </summary>
    public void Shutdown()
    {
        if (_shutdownStarted)
        {
            return;
        }

        _shutdownStarted = true;

        try
        {
            AppLog.Debug("アプリケーション終了処理開始");

            // UIイベントやセマフォ待ちを伴わない形で音声再生リソースを即時解放
            try
            {
                (audioPlayback as IDisposable)?.Dispose();
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, $"音声リソース解放エラー: {ex.Message}");
            }

            // メインスレッド非依存のDBシャットダウンをバックグラウンドで実行し、上限時間まで待機
            var completed = Task.Run(() => dbLock.ShutdownAsync(dbFactory)).Wait(ShutdownTimeout);

            if (completed)
            {
                AppLog.Information("アプリケーション終了処理完了");
            }
            else
            {
                AppLog.Warning($"アプリケーション終了処理がタイムアウトしました ({ShutdownTimeout.TotalMilliseconds}ms)。");
            }
        }
        catch (Exception ex)
        {
            var actual = ex is AggregateException { InnerExceptions.Count: 1 } agg ? agg.InnerException! : ex;
            AppLog.Error(actual, $"終了処理エラー: {actual.Message}");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
