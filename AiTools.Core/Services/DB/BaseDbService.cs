namespace AiTools.Core.Services.DB;

/// <summary>
/// DB操作サービスの基底クラス。
/// 排他制御・コンテキスト管理・ログ出力を提供します。
/// </summary>
public abstract class BaseDbService(DbServiceDependencies dependencies)
{
    /// <summary>
    /// DBコンテキストファクトリー。排他ロック内でのDB操作に使用します。
    /// </summary>
    private IDbContextFactory<AppDbContext> ContextFactory => dependencies.ContextFactory;

    /// <summary>
    /// データベースロックサービス。DB操作の排他制御に使用します。
    /// </summary>
    private IDatabaseLockService DbLock => dependencies.DbLock;

    /// <summary>
    /// キャッシュ済みロガーインスタンス
    /// </summary>
    private ILogger? _logger;

    /// <summary>
    /// ロガー。DB操作中のエラーや重要なイベントの記録に使用します。
    /// </summary>
    protected ILogger Logger => _logger ??= dependencies.LoggerFactory.CreateLogger(GetType());

    /// <summary>
    /// 排他ロック内でDB操作を実行します。
    /// </summary>
    protected async Task RunInLockAsync(Func<AppDbContext, Task> action, [CallerMemberName] string caller = "")
    {
        await DbLock.ExecuteLockedAsync(async () =>
        {
            await using var dbContext = await ContextFactory.CreateDbContextAsync();
            try
            {
                await action(dbContext);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "DBエラー {Caller}", caller);
                throw;
            }
        });
    }

    /// <summary>
    /// 排他ロック内で値を返すDB操作を実行します。
    /// </summary>
    protected async Task<T> RunInLockAsync<T>(Func<AppDbContext, Task<T>> action, [CallerMemberName] string caller = "")
    {
        return await DbLock.ExecuteLockedAsync(async () =>
        {
            await using var dbContext = await ContextFactory.CreateDbContextAsync();
            try
            {
                var ret = await action(dbContext);
                return ret;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "DBエラー {Caller}", caller);
                throw;
            }
        });
    }

    /// <summary>
    /// 音声参照の同期
    /// </summary>
    protected internal static void SyncAudioReferences(
        ICollection<AudioReference> existingRefs,
        IReadOnlyDictionary<TaskType, Guid> stateAudioIds,
        Guid historyId)
    {
        // DBにある既存の参照を更新（Stateと不一致なら無効化、一致なら有効化）
        foreach (var dbRef in existingRefs)
        {
            if (stateAudioIds.TryGetValue(dbRef.TaskType, out var activeId))
            {
                // 同じタスク種別で、IDが一致すれば有効、そうでなければ無効
                dbRef.IsEnabled = dbRef.AudioCacheId == activeId;
            }
            else
            {
                // Stateにそのタスク種別自体がない場合は無効
                dbRef.IsEnabled = false;
            }
        }

        // Stateにあって、まだDBに存在しない参照を新規追加
        foreach (var kvp in stateAudioIds)
        {
            var taskType = kvp.Key;
            var audioId = kvp.Value;

            // DBに「このタスク種別 且つ この音声ID」の組み合わせがなければ追加
            if (!existingRefs.Any(r => r.TaskType == taskType && r.AudioCacheId == audioId))
            {
                existingRefs.Add(new AudioReference
                {
                    HistoryId = historyId,
                    TaskType = taskType,
                    AudioCacheId = audioId,
                    IsEnabled = true
                });
            }
        }
    }
}
