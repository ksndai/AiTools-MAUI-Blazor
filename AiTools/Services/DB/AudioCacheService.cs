namespace AiTools.Services.DB;

/// <summary>
/// 音声キャッシュのメタデータを管理するサービスインターフェース
/// </summary>
public interface IAudioCacheService
{
    /// <summary>
    /// キャッシュレコードのデータベース登録
    /// </summary>
    Task AddAudioEntryAsync(Guid id, TimeSpan duration);

    /// <summary>
    /// 指定された識別子に紐づくレコードの削除
    /// </summary>
    Task DeleteAudioFileAsync(Guid id);

    /// <summary>
    /// 全ての音声キャッシュレコードの一括削除
    /// </summary>
    Task DeleteAllAudioFilesAsync();

    /// <summary>
    /// 音声キャッシュレコードの総数の取得
    /// </summary>
    Task<int> GetAudioCountAsync(AppPage? page = null, Guid? id = null);

    /// <summary>
    /// ページング処理を適用した一覧データの取得
    /// </summary>
    Task<List<AudioCacheDbDto>> GetAudioFilesPagedAsync(int startIndex, int count, AppPage? page = null, Guid? id = null);

    /// <summary>
    /// 他から参照されていない孤立したレコードの一括削除
    /// </summary>
    Task<List<Guid>> DeleteOrphanedAudioEntriesAsync();

    /// <summary>
    /// 有効なすべての音声キャッシュ識別子の取得
    /// </summary>
    Task<List<Guid>> GetValidAudioIdsAsync();
}

/// <summary>
/// データベースから取得した音声情報の伝達用データ転送レコード
/// </summary>
public record AudioCacheDbDto(
    int ReferenceId,
    Guid AudioId,
    DateTime CreatedAt,
    TimeSpan Duration,
    Guid HistoryId,
    string Title,
    AppPage Page,
    TaskType TaskType,
    bool IsEnabled
);

/// <summary>
/// 音声キャッシュデータベース操作サービス実装クラス
/// </summary>
public class AudioCacheService(DbServiceDependencies db) : BaseDbService(db), IAudioCacheService
{
    /// <summary>
    /// キャッシュレコードのデータベース登録
    /// </summary>
    public async Task AddAudioEntryAsync(Guid id, TimeSpan duration)
    {
        await RunInLockAsync(async (dbContext) =>
        {
            // 既存レコードの確認
            var existing = await dbContext.AudioCaches.FindAsync(id);
            if (existing is not null)
            {
                // 既存レコードのプロパティを更新
                existing.CreatedAt = DateTime.Now;
                existing.Duration = duration;
                await dbContext.SaveChangesAsync();
                return;
            }

            // 新規レコードの生成と保存
            var entry = new AudioCache
            {
                Id = id,
                CreatedAt = DateTime.Now,
                Duration = duration
            };

            dbContext.AudioCaches.Add(entry);
            await dbContext.SaveChangesAsync();
        });
    }

    /// <summary>
    /// 指定された識別子に紐づくレコードの削除
    /// </summary>
    public async Task DeleteAudioFileAsync(Guid id)
    {
        await RunInLockAsync(async (dbContext) =>
        {
            // 対象レコードの取得と削除実行
            var entry = await dbContext.AudioCaches.FindAsync(id);
            if (entry is not null)
            {
                dbContext.AudioCaches.Remove(entry);
                await dbContext.SaveChangesAsync();
            }
        });
    }

    /// <summary>
    /// 全ての音声キャッシュレコードの一括削除
    /// </summary>
    public async Task DeleteAllAudioFilesAsync()
    {
        await RunInLockAsync(async (dbContext) =>
        {
            // 一括削除クエリの実行
            await dbContext.AudioCaches.ExecuteDeleteAsync();
        });
    }

    /// <summary>
    /// 音声キャッシュレコードの総数の取得
    /// </summary>
    public Task<int> GetAudioCountAsync(AppPage? page = null, Guid? id = null) =>
        RunInLockAsync(async (dbContext) =>
        {
            var query = dbContext.AudioReferences.AsQueryable();
            if (page.HasValue)
            {
                query = query.Where(a => a.History.Page == page.Value);
            }
            if (id.HasValue)
            {
                query = query.Where(a => a.HistoryId == id.Value);
            }
            return await query.CountAsync();
        });

    /// <summary>
    /// ページング処理を適用した一覧データの取得
    /// </summary>
    public Task<List<AudioCacheDbDto>> GetAudioFilesPagedAsync(int startIndex, int count, AppPage? page = null, Guid? id = null) =>
        RunInLockAsync(async (dbContext) =>
        {
            var query = dbContext.AudioReferences.AsNoTracking();

            if (page.HasValue)
            {
                query = query.Where(afr => afr.History.Page == page.Value);
            }
            if (id.HasValue)
            {
                query = query.Where(afr => afr.HistoryId == id.Value);
            }

            var rawData = await query
                .AsNoTracking()
                .OrderByDescending(afr => afr.AudioCache.CreatedAt)
                .Skip(startIndex)
                .Take(count)
                .Select(afr => new AudioCacheDbDto(
                    afr.Id,
                    afr.AudioCacheId,
                    afr.AudioCache.CreatedAt,
                    afr.AudioCache.Duration,
                    afr.HistoryId,
                    afr.History.Title,
                    afr.History.Page,
                    afr.TaskType,
                    afr.IsEnabled
                ))
                .ToListAsync();

            return rawData;
        });

    /// <summary>
    /// 他から参照されていない孤立したレコードの一括削除
    /// </summary>
    public async Task<List<Guid>> DeleteOrphanedAudioEntriesAsync()
    {
        return await RunInLockAsync(async (dbContext) =>
        {
            // 参照を持たない孤立キャッシュレコードの抽出
            var orphanedEntries = await dbContext.AudioCaches
                .Where(entry => !dbContext.AudioReferences.Any(rf => rf.AudioCacheId == entry.Id))
                .ToListAsync();

            var deletedIds = orphanedEntries.Select(e => e.Id).ToList();

            // 対象データが存在する場合の範囲削除と保存処理
            if (deletedIds.Count != 0)
            {
                dbContext.AudioCaches.RemoveRange(orphanedEntries);
                await dbContext.SaveChangesAsync();
            }

            return deletedIds;
        });
    }

    /// <summary>
    /// 有効なすべての音声キャッシュ識別子の取得
    /// </summary>
    public Task<List<Guid>> GetValidAudioIdsAsync() =>
        RunInLockAsync(async dbContext =>
            await dbContext.AudioCaches.Select(e => e.Id).ToListAsync());
}