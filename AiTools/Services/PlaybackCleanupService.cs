namespace AiTools.Services;

/// <summary>
/// 音声再生クリーンアップ制御のインターフェース
/// </summary>
public interface IPlaybackCleanupService
{
    /// <summary>
    /// 削除対象IDに関連する再生中音声の停止処理
    /// </summary>
    Task StopIfActiveAsync(Guid id);

    /// <summary>
    /// 再生中音声の停止処理
    /// </summary>
    Task StopAsync();
}

/// <summary>
/// 音声再生クリーンアップ制御の実装クラス
/// </summary>
public class PlaybackCleanupService(
    DbServiceDependencies db,
    IAudioPlaybackService audioPlaybackService,
    IActiveAudioTracker activeAudioTracker) : BaseDbService(db), IPlaybackCleanupService
{
    /// <summary>
    /// 削除対象IDに関連する再生中音声の停止処理
    /// </summary>
    public async Task StopIfActiveAsync(Guid id)
    {
        // 再生中リクエストの取得
        var currentRequest = activeAudioTracker.CurrentRequest;
        if (currentRequest is null)
        {
            return;
        }

        // 関連性の判定処理
        bool isDirectMatch = currentRequest.AudioId == id || currentRequest.HistoryId == id;

        // 関連性検出時の再生停止処理
        if (isDirectMatch)
        {
            Logger.LogInformation(
                "削除対象のID ({Id}) が現在再生中の音声 (AudioId: {AudioId}) と関連しているため、再生を停止します。",
                id, currentRequest.AudioId);

            try
            {
                // 音声再生の停止
                await audioPlaybackService.StopAsync();
            }
            catch (Exception ex)
            {
                // 停止処理エラーのログ出力
                Logger.LogError(ex, "削除に伴う音声再生の停止処理中にエラーが発生しました。");
            }
        }
    }

    /// <summary>
    /// 再生中音声の停止処理
    /// </summary>
    public async Task StopAsync()
    {
        await audioPlaybackService.StopAsync();
    }
}