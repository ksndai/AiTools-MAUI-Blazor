namespace AiTools.Core.Services.DB;

/// <summary>
/// 履歴の永続化および取得を管理するサービスインターフェース
/// </summary>
public interface IHistoryService
{
    /// <summary>
    /// 履歴情報の保存または更新処理（不要になった旧音声キャッシュをDBから削除し、削除した音声ID一覧を返却）
    /// </summary>
    Task<List<Guid>> AddHistoryAsync(History entry, IReadOnlyDictionary<TaskType, Guid> audioCacheIds);

    /// <summary>
    /// 保存されている履歴の総数の取得
    /// </summary>
    Task<int> GetHistoryCountAsync(AppPage? page = null);

    /// <summary>
    /// ページング処理を適用した履歴一覧の取得
    /// </summary>
    Task<List<DisplayHistoryInfo>> GetHistoriesPagedAsync(int startIndex, int count, AppPage? page = null);

    /// <summary>
    /// 指定された識別子に一致する詳細履歴の取得
    /// </summary>
    Task<History?> GetHistoryByIdAsync(Guid id);

    /// <summary>
    /// 指定された履歴と関連する音声メタデータの削除を行い、物理削除対象となる音声ID一覧を返却
    /// </summary>
    Task<List<Guid>> DeleteHistoryAsync(Guid id);

    /// <summary>
    /// すべての履歴および関連音声キャッシュメタデータのバッチ削除
    /// </summary>
    Task DeleteAllHistoriesAsync();

    /// <summary>
    /// URL一覧に対応する履歴状態マッピング情報の取得
    /// </summary>
    Task<Dictionary<string, UrlHistoryStatus>> GetUrlStatusesAsync(IEnumerable<string> urls);

    /// <summary>
    /// 生成結果がすべて空の不要履歴データのバッチ削除を行い、削除した履歴ID一覧を返却
    /// </summary>
    Task<List<Guid>> DeleteEmptyHistoriesAsync(IReadOnlyCollection<Guid>? excludedHistoryIds = null);

    /// <summary>
    /// 指定日時より前に作成された期限切れ履歴データのバッチ削除を行い、削除した履歴ID一覧と音声ID一覧を返却
    /// </summary>
    Task<(List<Guid> DeletedHistoryIds, List<Guid> DeletedAudioIds)> DeleteExpiredHistoriesAsync(
        DateTime threshold,
        IReadOnlyCollection<Guid>? excludedHistoryIds = null);
}

/// <summary>
/// 履歴情報のデータベース管理サービス実装クラス
/// </summary>
public class HistoryService(DbServiceDependencies db) : BaseDbService(db), IHistoryService
{
    /// <summary>
    /// 履歴情報の保存または更新処理（不要になった旧音声キャッシュをDBから削除し、削除した音声ID一覧を返却）
    /// </summary>
    public Task<List<Guid>> AddHistoryAsync(History entry, IReadOnlyDictionary<TaskType, Guid> audioCacheIds) =>
        RunInLockAsync(async dbContext =>
        {
            List<Guid> removedAudioIds = [];

            // 関連データを含めた既存レコードの取得
            var existing = await dbContext.Histories
                .Include(s => s.Comments)
                .Include(s => s.PodcastDialogues)
                .Include(s => s.AudioCaches)
                .FirstOrDefaultAsync(s => s.Id == entry.Id);

            if (existing is not null)
            {
                // 基本プロパティの更新処理
                entry.CreatedAt = existing.CreatedAt;
                dbContext.Entry(existing).CurrentValues.SetValues(entry);

                // 関連するコメント情報の同期処理
                dbContext.Comments.RemoveRange(existing.Comments);
                existing.Comments = entry.Comments;

                // ポッドキャスト対話情報の同期処理
                dbContext.PodcastDialogues.RemoveRange(existing.PodcastDialogues);
                existing.PodcastDialogues = entry.PodcastDialogues;

                // 現在のStateに含まれない、またはIDが差し替わった旧音声キャッシュをDBから削除
                var obsoleteAudios = existing.AudioCaches
                    .Where(a => !audioCacheIds.TryGetValue(a.TaskType, out var activeId) || a.Id != activeId)
                    .ToList();

                if (obsoleteAudios.Count > 0)
                {
                    removedAudioIds = [.. obsoleteAudios.Select(a => a.Id)];
                    dbContext.AudioCaches.RemoveRange(obsoleteAudios);
                }
            }
            else
            {
                // 新規履歴レコードの追加処理
                dbContext.Histories.Add(entry);
            }

            // 変更内容のデータベース保存
            await dbContext.SaveChangesAsync();
            return removedAudioIds;
        });

    /// <summary>
    /// 保存されている履歴の総数の取得
    /// </summary>
    public Task<int> GetHistoryCountAsync(AppPage? page = null)
    {
        return RunInLockAsync(async db =>
        {
            var query = db.Histories.AsQueryable();
            if (page.HasValue)
            {
                query = query.Where(s => s.Page == page.Value);
            }
            return await query.CountAsync();
        });
    }

    /// <summary>
    /// ページング処理を適用した履歴一覧の取得
    /// </summary>
    public async Task<List<DisplayHistoryInfo>> GetHistoriesPagedAsync(int startIndex, int count, AppPage? page = null)
    {
        return await RunInLockAsync(async (dbContext) =>
        {
            var query = dbContext.Histories.AsNoTracking();

            if (page.HasValue)
            {
                query = query.Where(s => s.Page == page.Value);
            }

            var rawItems = await query
                .OrderByDescending(h => h.CreatedAt)
                .Skip(startIndex)
                .Take(count)
                .Select(s => new
                {
                    s.Id,
                    s.Title,
                    s.CreatedAt,
                    s.Page,
                    s.OriginalUrl,
                    LlmLogs = s.LlmExecutionLogs
                        .Select(l => new
                        {
                            l.TaskType,
                            l.ProviderType,
                            l.ModelName,
                            l.ExecutedAt
                        })
                        .ToList(),
                    AudioTypes = s.AudioCaches
                        .Select(a => a.TaskType)
                        .ToList(),
                    HasResult = !string.IsNullOrEmpty(s.Summary)
                             || !string.IsNullOrEmpty(s.CommentAnalysis)
                             || s.PodcastDialogues.Any()
                             || s.AudioCaches.Any()
                })
                .ToListAsync();

            return rawItems.Select(raw =>
            {
                var latestAiLog = raw.LlmLogs
                        .Where(l => l.ProviderType.HasValue)
                        .MaxBy(l => l.ExecutedAt);

                return new DisplayHistoryInfo
                {
                    Id = raw.Id,
                    Title = raw.Title,
                    CreatedAt = raw.CreatedAt,
                    Page = raw.Page,
                    ModelName = latestAiLog?.ModelName,
                    ProviderType = latestAiLog?.ProviderType,
                    OriginalUrl = raw.OriginalUrl,
                    LlmLogTypes = raw.LlmLogs.Select(l => l.TaskType).Distinct().ToOrderedTaskList(),
                    AudioTypes = raw.AudioTypes.ToOrderedTaskList(),
                    HasResult = raw.HasResult
                };
            }).ToList();
        });
    }

    /// <summary>
    /// 指定された識別子に一致する詳細履歴の取得
    /// </summary>
    public Task<History?> GetHistoryByIdAsync(Guid id)
    {
        return RunInLockAsync(async (dbContext) =>
        {
            // 指定識別子に対応する詳細レコードの抽出処理
            return await dbContext.Histories
                .Include(s => s.Comments)
                .Include(s => s.PodcastDialogues)
                .Include(s => s.AudioCaches)
                .AsSplitQuery()
                .FirstOrDefaultAsync(h => h.Id == id);
        });
    }

    /// <summary>
    /// 指定された履歴と関連する音声メタデータの削除を行い、物理削除対象となる孤立音声ID一覧を返却
    /// </summary>
    public Task<List<Guid>> DeleteHistoryAsync(Guid id) =>
        RunInLockAsync(dbContext => HistoryDeletionOperations.DeleteHistoryAsync(dbContext, id));

    /// <summary>
    /// すべての履歴および関連音声キャッシュメタデータのバッチ削除
    /// </summary>
    public Task DeleteAllHistoriesAsync() =>
        RunInLockAsync(HistoryDeletionOperations.DeleteAllHistoriesAsync);

    /// <summary>
    /// URL一覧に対応する履歴状態マッピング情報の取得
    /// </summary>
    public async Task<Dictionary<string, UrlHistoryStatus>> GetUrlStatusesAsync(IEnumerable<string> urls)
    {
        // 指定URLリストの無効値除外と重複排除
        var urlList = urls.Where(u => !string.IsNullOrEmpty(u)).Distinct().ToList();
        if (urlList.Count == 0)
        {
            return [];
        }

        return await RunInLockAsync(async db =>
        {
            var list = await db.Histories
                .AsNoTracking()
                .Where(s => urlList.Contains(s.OriginalUrl))
                .OrderBy(s => s.CreatedAt)
                .Select(s => new
                {
                    s.OriginalUrl,
                    s.Id,
                    HasResult = !string.IsNullOrEmpty(s.Summary)
                             || !string.IsNullOrEmpty(s.CommentAnalysis)
                             || s.PodcastDialogues.Any()
                             || s.AudioCaches.Any()
                })
                .ToListAsync();

            var result = new Dictionary<string, UrlHistoryStatus>();
            foreach (var item in list)
            {
                result[item.OriginalUrl] = new UrlHistoryStatus(item.Id, item.HasResult);
            }
            return result;
        });
    }

    /// <summary>
    /// 生成結果がすべて空の不要履歴データのバッチ削除を行い、削除した履歴ID一覧を返却
    /// </summary>
    public Task<List<Guid>> DeleteEmptyHistoriesAsync(IReadOnlyCollection<Guid>? excludedHistoryIds = null) =>
        RunInLockAsync(dbContext => HistoryDeletionOperations.DeleteEmptyHistoriesAsync(dbContext, excludedHistoryIds));

    /// <summary>
    /// 指定日時より前に作成された期限切れ履歴データのバッチ削除を行い、削除した履歴ID一覧と音声ID一覧を返却
    /// </summary>
    public Task<(List<Guid> DeletedHistoryIds, List<Guid> DeletedAudioIds)> DeleteExpiredHistoriesAsync(
        DateTime threshold,
        IReadOnlyCollection<Guid>? excludedHistoryIds = null) =>
        RunInLockAsync(dbContext => HistoryDeletionOperations.DeleteExpiredHistoriesAsync(dbContext, threshold, excludedHistoryIds));
}
