namespace AiTools.Services;

/// <summary>
/// 履歴削除に伴うDB操作、物理ファイル管理、再生停止およびワークフロー停止の統合管理インターフェース
/// </summary>
public interface IHistoryManager
{
    /// <summary>
    /// 指定された履歴と関連データ・物理音声ファイルの安全な削除
    /// </summary>
    Task DeleteHistoryAsync(Guid id);

    /// <summary>
    /// すべての履歴および関連音声ファイルの安全な一括削除
    /// </summary>
    Task DeleteAllHistoriesAsync();

    /// <summary>
    /// 生成結果が空の不要履歴と関連一時ファイルの安全な一括削除
    /// </summary>
    Task<int> DeleteEmptyHistoriesAsync();

    /// <summary>
    /// 指定日時より前に作成された期限切れ履歴と関連物理ファイルの安全な一括削除
    /// </summary>
    Task<int> DeleteExpiredHistoriesAsync(DateTime threshold);
}

/// <summary>
/// 履歴削除に伴うDB操作、物理ファイル管理、再生停止およびワークフロー停止の統合管理サービスの実装
/// </summary>
public class HistoryManager(
    IHistoryService historyService,
    IAudioFileManager audioFileManager,
    IPlaybackCleanupService playbackCleanupService,
    IWorkflowManagerService workflowManagerService) : IHistoryManager
{
    /// <summary>
    /// 指定された履歴と関連データ・物理音声ファイルの安全な削除
    /// </summary>
    public async Task DeleteHistoryAsync(Guid id)
    {
        workflowManagerService.CancelAllWorkflows(id);
        await playbackCleanupService.StopIfActiveAsync(id);

        var audioIdsToDelete = await historyService.DeleteHistoryAsync(id);

        foreach (var audioId in audioIdsToDelete)
        {
            audioFileManager.DeletePhysicalFiles(audioId);
        }

        audioFileManager.DeleteYouTubeAudioFiles(id);
    }

    /// <summary>
    /// すべての履歴および関連音声ファイルの安全な一括削除
    /// </summary>
    public async Task DeleteAllHistoriesAsync()
    {
        await playbackCleanupService.StopAsync();
        await historyService.DeleteAllHistoriesAsync();

        audioFileManager.DeleteAllPhysicalFiles();
        audioFileManager.DeleteAllYouTubeAudioFiles();
    }

    /// <summary>
    /// 生成結果が空の不要履歴と関連一時ファイルの安全な一括削除
    /// </summary>
    public async Task<int> DeleteEmptyHistoriesAsync()
    {
        var deletedIds = await historyService.DeleteEmptyHistoriesAsync();

        foreach (var id in deletedIds)
        {
            audioFileManager.DeleteYouTubeAudioFiles(id);
        }

        return deletedIds.Count;
    }

    /// <summary>
    /// 指定日時より前に作成された期限切れ履歴と関連物理ファイルの安全な一括削除
    /// </summary>
    public async Task<int> DeleteExpiredHistoriesAsync(DateTime threshold)
    {
        var (deletedHistoryIds, orphanedAudioIds) = await historyService.DeleteExpiredHistoriesAsync(threshold);

        foreach (var audioId in orphanedAudioIds)
        {
            audioFileManager.DeletePhysicalFiles(audioId);
        }

        foreach (var id in deletedHistoryIds)
        {
            audioFileManager.DeleteYouTubeAudioFiles(id);
        }

        return deletedHistoryIds.Count;
    }
}
