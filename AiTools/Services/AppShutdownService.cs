namespace AiTools.Services;

/// <summary>
/// アプリケーション終了時のクリーンアップ処理を提供するインターフェース
/// </summary>
public interface IAppShutdownService
{
    /// <summary>
    /// アプリケーション終了に伴うリソースの解放とシャットダウン処理
    /// </summary>
    Task ShutdownAsync();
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
    /// 終了処理が開始されたか管理するフラグ
    /// </summary>
    private int _shutdownStarted;

    /// <summary>
    /// アプリケーション終了に伴うリソースの解放とシャットダウン処理
    /// </summary>
    public async Task ShutdownAsync()
    {
        try
        {
            if (Interlocked.Exchange(ref _shutdownStarted, 1) != 0)
            {
                return;
            }

            Log.Debug("アプリケーション終了処理開始");

            // 音声再生サービスの停止
            await audioPlayback.StopAsync();

            // データベースの正常終了と接続解除
            await dbLock.ShutdownAsync(dbFactory);

            // ログのフラッシュと正常終了の記録
            Log.Information("アプリケーション終了処理完了");
        }
        catch (Exception ex)
        {
            // 終了処理中の致命的なエラーの出力
            Log.Error(ex, "終了処理エラー: {Message}", ex.Message);
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
