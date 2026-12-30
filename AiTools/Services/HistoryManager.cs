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
    IWorkflowManagerService workflowManagerService) : IHistoryManager
{
    public async Task DeleteHistoryAsync(Guid id)
    {
        workflowManagerService.CancelWorkflow(id);

        var audioIdsToDelete = await historyService.DeleteHistoryAsync(id);

        foreach (var audioId in audioIdsToDelete)
        {
            await audioFileManager.DeletePhysicalFilesAsync(audioId);
        }

        AppLog.Information($"履歴を削除しました: {id}");
    }

    public async Task DeleteAllHistoriesAsync()
    {
        workflowManagerService.CancelAllWorkflows();
        await historyService.DeleteAllHistoriesAsync();
        await audioFileManager.DeleteAllPhysicalFilesAsync();

        AppLog.Information("すべての履歴を削除しました。");
    }

    public async Task<int> DeleteEmptyHistoriesAsync()
    {
        var activeIds = workflowManagerService.GetActiveWorkflowIds();
        var deletedIds = await historyService.DeleteEmptyHistoriesAsync(activeIds);

        if (deletedIds.Count > 0)
        {
            AppLog.Debug($"空の履歴を削除しました: {deletedIds.Count}件");
        }

        return deletedIds.Count;
    }

    public async Task<int> DeleteExpiredHistoriesAsync(DateTime threshold)
    {
        var activeIds = workflowManagerService.GetActiveWorkflowIds();
        var (deletedHistoryIds, deletedAudioIds) = await historyService.DeleteExpiredHistoriesAsync(threshold, activeIds);

        foreach (var audioId in deletedAudioIds)
        {
            await audioFileManager.DeletePhysicalFilesAsync(audioId);
        }

        return deletedHistoryIds.Count;
    }
}
