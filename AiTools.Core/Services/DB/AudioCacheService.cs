namespace AiTools.Core.Services.DB;

/// <summary>
/// 音声キャッシュのメタデータを管理するサービスインターフェース
/// </summary>
public interface IAudioCacheService
{
    /// <summary>
    /// キャッシュレコードの登録または上書き（同一履歴・タスクの旧レコードがあれば削除して旧IDを返却）
    /// </summary>
    Task<Guid?> UpsertAudioEntryAsync(Guid id, Guid historyId, TaskType taskType, TimeSpan duration);

    /// <summary>
    /// 指定された識別子に紐づくレコードの削除
    /// </summary>
    Task DeleteAudioFileAsync(Guid id);

    /// <summary>
    /// 指定された複数識別子に紐づくレコードの一括削除
    /// </summary>
    Task<int> DeleteAudioFilesAsync(IReadOnlyCollection<Guid> ids);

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
    /// 有効なすべての音声キャッシュ識別子の取得
    /// </summary>
    Task<List<Guid>> GetValidAudioIdsAsync();
}

/// <summary>
/// データベースから取得した音声情報の伝達用データ転送レコード
/// </summary>
public record AudioCacheDbDto(
    Guid AudioId,
    DateTime CreatedAt,
    TimeSpan Duration,
    Guid HistoryId,
    string Title,
    AppPage Page,
    TaskType TaskType
);

/// <summary>
/// 音声キャッシュデータベース操作サービス実装クラス
/// </summary>
public class AudioCacheService(DbServiceDependencies db) : BaseDbService(db), IAudioCacheService
{
    /// <summary>
    /// キャッシュレコードの登録または上書き（同一履歴・タスクの旧レコードがあれば削除して旧IDを返却）
    /// </summary>
    public Task<Guid?> UpsertAudioEntryAsync(Guid id, Guid historyId, TaskType taskType, TimeSpan duration) =>
        RunInLockAsync<Guid?>(async dbContext =>
        {
            Guid? replacedAudioId = null;

            // 同一(HistoryId, TaskType)の既存レコードがあれば確認
            var existing = await dbContext.AudioCaches
                .FirstOrDefaultAsync(a => a.HistoryId == historyId && a.TaskType == taskType);

            if (existing is not null)
            {
                if (existing.Id == id)
                {
                    existing.CreatedAt = DateTime.Now;
                    existing.Duration = duration;
                    await dbContext.SaveChangesAsync();
                    return null;
                }

                replacedAudioId = existing.Id;
                dbContext.AudioCaches.Remove(existing);
                await dbContext.SaveChangesAsync();
            }

            // 新規レコードの登録
            dbContext.AudioCaches.Add(new AudioCache
            {
                Id = id,
                HistoryId = historyId,
                TaskType = taskType,
                CreatedAt = DateTime.Now,
                Duration = duration
            });
            await dbContext.SaveChangesAsync();

            return replacedAudioId;
        });

    /// <summary>
    /// 指定された識別子に紐づくレコードの削除
    /// </summary>
    public async Task DeleteAudioFileAsync(Guid id)
    {
        await RunInLockAsync(async dbContext =>
        {
            var entry = await dbContext.AudioCaches.FindAsync(id);
            if (entry is not null)
            {
                dbContext.AudioCaches.Remove(entry);
                await dbContext.SaveChangesAsync();
            }
        });
    }

    /// <summary>
    /// 指定された複数識別子に紐づくレコードの一括削除
    /// </summary>
    public Task<int> DeleteAudioFilesAsync(IReadOnlyCollection<Guid> ids)
    {
        if (ids.Count == 0)
        {
            return Task.FromResult(0);
        }

        return RunInLockAsync(async dbContext =>
            await dbContext.AudioCaches
                .Where(a => ids.Contains(a.Id))
                .ExecuteDeleteAsync());
    }

    /// <summary>
    /// 全ての音声キャッシュレコードの一括削除
    /// </summary>
    public async Task DeleteAllAudioFilesAsync()
    {
        await RunInLockAsync(async dbContext =>
        {
            await dbContext.AudioCaches.ExecuteDeleteAsync();
        });
    }

    /// <summary>
    /// 音声キャッシュレコードの総数の取得
    /// </summary>
    public Task<int> GetAudioCountAsync(AppPage? page = null, Guid? id = null) =>
        RunInLockAsync(async dbContext =>
        {
            var query = dbContext.AudioCaches.AsQueryable();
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
        RunInLockAsync(async dbContext =>
        {
            var query = dbContext.AudioCaches.AsNoTracking();

            if (page.HasValue)
            {
                query = query.Where(a => a.History.Page == page.Value);
            }
            if (id.HasValue)
            {
                query = query.Where(a => a.HistoryId == id.Value);
            }

            return await query
                .OrderByDescending(a => a.CreatedAt)
                .Skip(startIndex)
                .Take(count)
                .Select(a => new AudioCacheDbDto(
                    a.Id,
                    a.CreatedAt,
                    a.Duration,
                    a.HistoryId,
                    a.History.Title,
                    a.History.Page,
                    a.TaskType
                ))
                .ToListAsync();
        });

    /// <summary>
    /// 有効なすべての音声キャッシュ識別子の取得
    /// </summary>
    public Task<List<Guid>> GetValidAudioIdsAsync() =>
        RunInLockAsync(async dbContext =>
            await dbContext.AudioCaches.Select(e => e.Id).ToListAsync());
}