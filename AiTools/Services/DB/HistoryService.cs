namespace AiTools.Services.DB;

/// <summary>
/// 履歴の永続化および取得を管理するサービスインターフェース
/// </summary>
public interface IHistoryService
{
    /// <summary>
    /// 履歴情報の保存または更新処理
    /// </summary>
    Task AddHistoryAsync(IGenerationState state);

    /// <summary>
    /// テキスト読み上げ履歴の保存または更新処理
    /// </summary>
    Task AddSpeechHistoryAsync(SpeechPageState state);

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
    /// 指定された履歴と関連する音声メタデータの削除を行い、物理削除対象となる孤立音声ID一覧を返却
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
    /// エクスポート対象の履歴詳細リストの取得
    /// </summary>
    Task<List<History>> GetHistoriesForExportAsync(int maxCount);

    /// <summary>
    /// データベースに存在する履歴および音声の識別子セットの取得
    /// </summary>
    Task<(HashSet<Guid> HistoryIds, HashSet<Guid> AudioIds)> GetExistingIdsAsync();

    /// <summary>
    /// 履歴データと音声メタデータの一括挿入処理
    /// </summary>
    Task BulkInsertAsync(List<History> histories, Dictionary<Guid, AudioCache> newAudioEntries);

    /// <summary>
    /// 生成結果がすべて空の不要履歴データのバッチ削除を行い、削除した履歴ID一覧を返却
    /// </summary>
    Task<List<Guid>> DeleteEmptyHistoriesAsync();

    /// <summary>
    /// 指定日時より前に作成された期限切れ履歴データのバッチ削除を行い、削除した履歴ID一覧と孤立音声ID一覧を返却
    /// </summary>
    Task<(List<Guid> DeletedHistoryIds, List<Guid> OrphanedAudioIds)> DeleteExpiredHistoriesAsync(DateTime threshold);
}

/// <summary>
/// 履歴情報のデータベース管理サービス実装クラス
/// </summary>
public class HistoryService(DbServiceDependencies db) : BaseDbService(db), IHistoryService
{
    /// <summary>
    /// 履歴情報の保存または更新処理
    /// </summary>
    public async Task AddHistoryAsync(IGenerationState state)
    {
        await RunInLockAsync(async (dbContext) =>
        {
            // 状態情報からエンティティモデルへの変換
            var newEntry = state.MapStateToHistory();

            // 関連データを含めた既存レコードの取得
            var existing = await dbContext.Histories
                .Include(s => s.Comments)
                .Include(s => s.PodcastDialogues)
                .Include(s => s.AudioReferences)
                .FirstOrDefaultAsync(s => s.Id == state.HistoryId);

            if (existing is not null)
            {
                // 基本プロパティの更新処理
                newEntry.CreatedAt = existing.CreatedAt;
                dbContext.Entry(existing).CurrentValues.SetValues(newEntry);

                // 関連するコメント情報の同期処理
                dbContext.Comments.RemoveRange(existing.Comments);
                existing.Comments = newEntry.Comments;

                // ポッドキャスト対話情報の同期処理
                dbContext.PodcastDialogues.RemoveRange(existing.PodcastDialogues);
                existing.PodcastDialogues = newEntry.PodcastDialogues;

                // 紐づく音声ファイル参照レコードの同期処理
                SyncAudioReferences(
                    existing.AudioReferences,
                    state.AudioCacheIds,
                    state.HistoryId);
            }
            else
            {
                // 新規履歴レコードの追加処理
                dbContext.Histories.Add(newEntry);

                // 新規音声ファイル参照レコードの生成と紐づけ処理
                SyncAudioReferences(
                    newEntry.AudioReferences,
                    state.AudioCacheIds,
                    state.HistoryId);
            }

            // 変更内容のデータベース保存
            await dbContext.SaveChangesAsync();
        });
    }

    /// <summary>
    /// テキスト読み上げ履歴の保存または更新処理
    /// </summary>
    public async Task AddSpeechHistoryAsync(SpeechPageState state)
    {
        await RunInLockAsync(async (dbContext) =>
        {
            var existing = await dbContext.Histories
                .Include(s => s.AudioReferences)
                .FirstOrDefaultAsync(s => s.Id == state.Id);

            if (existing is not null)
            {
                existing.Title = state.Title;
                existing.Content = state.SpeechText;
                existing.Page = AppPage.Speech;

                SyncAudioReferences(
                    existing.AudioReferences,
                    state.AudioCacheIds,
                    state.Id);
            }
            else
            {
                var newEntry = new History
                {
                    Id = state.Id,
                    Title = state.Title,
                    Content = state.SpeechText,
                    Page = AppPage.Speech,
                    CreatedAt = DateTime.Now
                };

                dbContext.Histories.Add(newEntry);

                SyncAudioReferences(
                    newEntry.AudioReferences,
                    state.AudioCacheIds,
                    state.Id);
            }

            await dbContext.SaveChangesAsync();
        });
    }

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
                    AudioRefs = s.AudioReferences
                        .Where(a => a.IsEnabled)
                        .Select(a => a.TaskType)
                        .ToList(),
                    HasResult = !string.IsNullOrEmpty(s.Summary)
                             || !string.IsNullOrEmpty(s.CommentAnalysis)
                             || s.PodcastDialogues.Any()
                             || s.AudioReferences.Any()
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
                    AudioTypes = raw.AudioRefs.ToOrderedTaskList(),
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
                .Include(s => s.AudioReferences).ThenInclude(afr => afr.AudioCache)
                .AsSplitQuery()
                .FirstOrDefaultAsync(h => h.Id == id);
        });
    }

    /// <summary>
    /// 指定された履歴と関連する音声メタデータの削除を行い、物理削除対象となる孤立音声ID一覧を返却
    /// </summary>
    public async Task<List<Guid>> DeleteHistoryAsync(Guid id)
    {
        // 同一トランザクションにおける履歴および関連する音声メタデータレコードの一括削除処理
        return await RunInLockAsync(async (dbContext) =>
        {
            var history = await dbContext.Histories
                .Include(s => s.AudioReferences)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (history is null)
            {
                return [];
            }

            // 削除対象の音声キャッシュ識別子の抽出処理
            var targetAudioIds = history.AudioReferences
                .Select(r => r.AudioCacheId)
                .Distinct()
                .ToList();

            // 履歴レコードの削除処理
            dbContext.Histories.Remove(history);
            await dbContext.SaveChangesAsync();

            if (targetAudioIds.Count == 0)
            {
                return [];
            }

            // 孤立した音声キャッシュレコードの抽出処理
            var orphanedCacheIds = await dbContext.AudioCaches
                .Where(ac => targetAudioIds.Contains(ac.Id))
                .Where(ac => !dbContext.AudioReferences.Any(r => r.AudioCacheId == ac.Id))
                .Select(ac => ac.Id)
                .ToListAsync();

            if (orphanedCacheIds.Count > 0)
            {
                // 孤立した音声キャッシュレコードの削除処理
                var cachesToRemove = await dbContext.AudioCaches
                    .Where(ac => orphanedCacheIds.Contains(ac.Id))
                    .ToListAsync();

                dbContext.AudioCaches.RemoveRange(cachesToRemove);
                await dbContext.SaveChangesAsync();
            }

            return orphanedCacheIds;
        });
    }

    /// <summary>
    /// すべての履歴および関連音声キャッシュメタデータのバッチ削除
    /// </summary>
    public async Task DeleteAllHistoriesAsync()
    {
        await RunInLockAsync(async (dbContext) =>
        {
            await dbContext.Histories.ExecuteDeleteAsync();
            await dbContext.AudioCaches.ExecuteDeleteAsync();
        });
    }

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
                             || s.AudioReferences.Any()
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
    /// エクスポート対象の履歴詳細リストの取得
    /// </summary>
    public Task<List<History>> GetHistoriesForExportAsync(int maxCount)
    {
        return RunInLockAsync(async (dbContext) =>
        {
            // 関連エンティティをすべて含むエクスポート用非追跡データの取得処理
            var query = dbContext.Histories
                .Include(s => s.Comments)
                .Include(s => s.PodcastDialogues)
                .Include(s => s.AudioReferences).ThenInclude(a => a.AudioCache)
                .Include(s => s.LlmExecutionLogs)
                .OrderByDescending(s => s.CreatedAt)
                .Take(maxCount)
                .AsSplitQuery()
                .AsNoTracking();

            return await query.ToListAsync();
        });
    }

    /// <summary>
    /// データベースに存在するおよび音声の識別子セット取得
    /// </summary>
    public async Task<(HashSet<Guid> HistoryIds, HashSet<Guid> AudioIds)> GetExistingIdsAsync()
    {
        return await RunInLockAsync(async db =>
        {
            // 存在する全履歴識別子のセット取得
            var sIds = (await db.Histories.Select(s => s.Id).ToListAsync()).ToHashSet();
            // 存在する全音声識別子のセット取得
            var aIds = (await db.AudioCaches.Select(a => a.Id).ToListAsync()).ToHashSet();
            return (sIds, aIds);
        });
    }

    /// <summary>
    /// 履歴データと音声メタデータの一括挿入処理
    /// </summary>
    public async Task BulkInsertAsync(List<History> histories, Dictionary<Guid, AudioCache> newAudioEntries)
    {
        await RunInLockAsync(async db =>
        {
            // 新規音声メタデータの一括登録
            if (newAudioEntries.Count != 0)
            {
                await db.AudioCaches.AddRangeAsync(newAudioEntries.Values);
            }

            // 新規履歴本体データの一括登録
            await db.Histories.AddRangeAsync(histories);

            // 変更内容の保存処理
            await db.SaveChangesAsync();
        });
    }

    /// <summary>
    /// 生成結果がすべて空の不要履歴データのバッチ削除を行い、削除した履歴ID一覧を返却
    /// </summary>
    public async Task<List<Guid>> DeleteEmptyHistoriesAsync()
    {
        return await RunInLockAsync(async (dbContext) =>
        {
            var targets = await dbContext.Histories
                .Where(s => string.IsNullOrEmpty(s.Summary)
                         && string.IsNullOrEmpty(s.CommentAnalysis)
                         && !s.PodcastDialogues.Any()
                         && !s.AudioReferences.Any())
                .ToListAsync();

            if (targets.Count == 0)
            {
                return [];
            }

            var targetIds = targets.Select(s => s.Id).ToList();
            dbContext.Histories.RemoveRange(targets);
            await dbContext.SaveChangesAsync();
            return targetIds;
        });
    }

    /// <summary>
    /// 指定日時より前に作成された期限切れ履歴データのバッチ削除を行い、削除した履歴ID一覧と孤立音声ID一覧を返却
    /// </summary>
    public async Task<(List<Guid> DeletedHistoryIds, List<Guid> OrphanedAudioIds)> DeleteExpiredHistoriesAsync(DateTime threshold)
    {
        return await RunInLockAsync(async (dbContext) =>
        {
            var expiredData = await dbContext.Histories
                .Where(s => s.CreatedAt < threshold)
                .Select(s => new
                {
                    s.Id,
                    AudioCacheIds = s.AudioReferences.Select(r => r.AudioCacheId).ToList()
                })
                .ToListAsync();

            if (expiredData.Count == 0)
            {
                return ([], []);
            }

            var deletedHistoryIds = expiredData.Select(s => s.Id).ToList();
            var targetAudioIds = expiredData
                .SelectMany(s => s.AudioCacheIds)
                .Distinct()
                .ToList();

            await dbContext.Histories
                .Where(s => s.CreatedAt < threshold)
                .ExecuteDeleteAsync();

            if (targetAudioIds.Count == 0)
            {
                return (deletedHistoryIds, []);
            }

            var orphanedCacheIds = await dbContext.AudioCaches
                .Where(ac => targetAudioIds.Contains(ac.Id))
                .Where(ac => !dbContext.AudioReferences.Any(r => r.AudioCacheId == ac.Id))
                .Select(ac => ac.Id)
                .ToListAsync();

            if (orphanedCacheIds.Count > 0)
            {
                await dbContext.AudioCaches
                    .Where(ac => orphanedCacheIds.Contains(ac.Id))
                    .ExecuteDeleteAsync();
            }

            return (deletedHistoryIds, orphanedCacheIds);
        });
    }
}