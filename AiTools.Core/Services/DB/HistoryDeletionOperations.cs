namespace AiTools.Core.Services.DB;

/// <summary>
/// 履歴削除のトランザクション付き共通DB操作
/// </summary>
public static class HistoryDeletionOperations
{
    /// <summary>
    /// 指定された単一履歴を削除し（AudioCachesはCascade Delete）、物理削除対象となる音声ID一覧を返す
    /// </summary>
    public static async Task<List<Guid>> DeleteHistoryAsync(AppDbContext dbContext, Guid id)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var exists = await dbContext.Histories.AnyAsync(h => h.Id == id);
        if (!exists)
        {
            return [];
        }

        var audioIds = await dbContext.AudioCaches
            .Where(a => a.HistoryId == id)
            .Select(a => a.Id)
            .ToListAsync();

        await dbContext.Histories
            .Where(h => h.Id == id)
            .ExecuteDeleteAsync();

        await transaction.CommitAsync();
        return audioIds;
    }

    /// <summary>
    /// すべての履歴および関連音声キャッシュ（Cascade Delete）を一括削除する
    /// </summary>
    public static async Task DeleteAllHistoriesAsync(AppDbContext dbContext)
    {
        await dbContext.Histories.ExecuteDeleteAsync();
    }

    /// <summary>
    /// 生成結果がすべて空の履歴を削除する（excludedHistoryIds に含まれる実行中履歴は除外）
    /// </summary>
    public static async Task<List<Guid>> DeleteEmptyHistoriesAsync(
        AppDbContext dbContext,
        IReadOnlyCollection<Guid>? excludedHistoryIds = null)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        IQueryable<History> query = dbContext.Histories
            .Where(s => string.IsNullOrEmpty(s.Summary)
                     && string.IsNullOrEmpty(s.CommentAnalysis)
                     && !s.PodcastDialogues.Any()
                     && !s.AudioCaches.Any());

        if (excludedHistoryIds is { Count: > 0 })
        {
            query = query.Where(s => !excludedHistoryIds.Contains(s.Id));
        }

        var targetIds = await query.Select(s => s.Id).ToListAsync();
        if (targetIds.Count == 0)
        {
            return [];
        }

        await dbContext.Histories
            .Where(s => targetIds.Contains(s.Id))
            .ExecuteDeleteAsync();

        await transaction.CommitAsync();
        return targetIds;
    }

    /// <summary>
    /// 指定日時より前に作成された期限切れ履歴を削除し（AudioCachesはCascade Delete）、
    /// 削除した履歴ID一覧と物理削除対象の音声ID一覧を返す（excludedHistoryIds に含まれる実行中履歴は除外）
    /// </summary>
    public static async Task<(List<Guid> DeletedHistoryIds, List<Guid> DeletedAudioIds)> DeleteExpiredHistoriesAsync(
        AppDbContext dbContext,
        DateTime threshold,
        IReadOnlyCollection<Guid>? excludedHistoryIds = null)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        IQueryable<History> query = dbContext.Histories
            .Where(s => s.CreatedAt < threshold);

        if (excludedHistoryIds is { Count: > 0 })
        {
            query = query.Where(s => !excludedHistoryIds.Contains(s.Id));
        }

        var expiredData = await query
            .Select(s => new
            {
                s.Id,
                AudioCacheIds = s.AudioCaches.Select(a => a.Id).ToList()
            })
            .ToListAsync();

        if (expiredData.Count == 0)
        {
            return ([], []);
        }

        var deletedHistoryIds = expiredData.Select(s => s.Id).ToList();
        var deletedAudioIds = expiredData
            .SelectMany(s => s.AudioCacheIds)
            .ToList();

        await dbContext.Histories
            .Where(s => deletedHistoryIds.Contains(s.Id))
            .ExecuteDeleteAsync();

        await transaction.CommitAsync();
        return (deletedHistoryIds, deletedAudioIds);
    }
}
