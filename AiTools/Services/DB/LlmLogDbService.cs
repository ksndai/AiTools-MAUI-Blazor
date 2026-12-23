namespace AiTools.Services.DB;

/// <summary>
/// LLM実行ログのデータベース永続化および取得を管理するサービスインターフェース
/// </summary>
public interface ILlmLogDbService
{
    /// <summary>
    /// 実行ログの追加保存処理
    /// </summary>
    Task AddLogAsync(LlmLogDto log);

    /// <summary>
    /// 指定履歴およびタスク種別に紐づく実行ログ一覧を取得（新しい順）
    /// </summary>
    Task<List<LlmLogDto>> GetLogsAsync(Guid id, TaskType taskType);

    /// <summary>
    /// 最新の実行ログ一覧を取得（新しい順）
    /// </summary>
    Task<List<LlmLogDto>> GetLatestLogsAsync(int count);

    /// <summary>
    /// 指定履歴（および任意でタスク種別）の実行ログが存在するか確認
    /// </summary>
    Task<bool> HasLogsAsync(Guid id, TaskType? taskType = null);

    /// <summary>
    /// 指定履歴におけるタスク種別ごとのログ件数を取得
    /// </summary>
    Task<Dictionary<TaskType, int>> GetLogCountsPerTaskAsync(Guid id);
}

/// <summary>
/// LLM実行ログのデータベース操作サービス実装クラス
/// </summary>
public class LlmLogDbService(DbServiceDependencies db) : BaseDbService(db), ILlmLogDbService
{
    private static Expression<Func<LlmExecutionLog, LlmLogDto>> ProjectToDto => l => new LlmLogDto(
        l.Id,
        l.HistoryId,
        l.TaskType,
        l.ProviderType,
        l.ModelName,
        l.SystemPrompt,
        l.UserPrompt,
        l.OutputText,
        l.Thought,
        l.AttemptNumber,
        l.MaxAttempts,
        l.ElapsedMilliseconds,
        l.ExecutedAt,
        l.IsSuccess,
        l.ErrorMessage,
        l.RawRequestJson,
        l.RawResponseJson
    );

    /// <summary>
    /// 実行ログの追加保存処理
    /// </summary>
    public async Task AddLogAsync(LlmLogDto log)
    {
        await RunInLockAsync(async (dbContext) =>
        {
            var entity = new LlmExecutionLog
            {
                Id = log.Id,
                HistoryId = log.HistoryId,
                TaskType = log.TaskType,
                ProviderType = log.ProviderType,
                ModelName = log.ModelName,
                SystemPrompt = log.SystemPrompt,
                UserPrompt = log.UserPrompt,
                OutputText = log.OutputText,
                Thought = log.Thought,
                AttemptNumber = log.AttemptNumber,
                MaxAttempts = log.MaxAttempts,
                ElapsedMilliseconds = log.ElapsedMilliseconds,
                ExecutedAt = log.ExecutedAt,
                IsSuccess = log.IsSuccess,
                ErrorMessage = log.ErrorMessage,
                RawRequestJson = log.RawRequestJson,
                RawResponseJson = log.RawResponseJson
            };
            dbContext.LlmExecutionLogs.Add(entity);
            await dbContext.SaveChangesAsync();
        });
    }

    /// <summary>
    /// 指定履歴およびタスク種別に紐づく実行ログ一覧を取得（新しい順）
    /// </summary>
    public Task<List<LlmLogDto>> GetLogsAsync(Guid id, TaskType taskType) =>
        RunInLockAsync(async (dbContext) =>
        {
            return await dbContext.LlmExecutionLogs
                .AsNoTracking()
                .Where(l => l.HistoryId == id && l.TaskType == taskType)
                .OrderByDescending(l => l.ExecutedAt)
                .Select(ProjectToDto)
                .ToListAsync();
        });

    /// <summary>
    /// 最新の実行ログ一覧を取得（新しい順）
    /// </summary>
    public Task<List<LlmLogDto>> GetLatestLogsAsync(int count) =>
        RunInLockAsync(async (dbContext) =>
        {
            return await dbContext.LlmExecutionLogs
                .AsNoTracking()
                .OrderByDescending(l => l.ExecutedAt)
                .Take(count)
                .Select(ProjectToDto)
                .ToListAsync();
        });

    /// <summary>
    /// 指定履歴（および任意でタスク種別）の実行ログが存在するか確認
    /// </summary>
    public Task<bool> HasLogsAsync(Guid id, TaskType? taskType = null)
    {
        return RunInLockAsync(async (dbContext) =>
        {
            var query = dbContext.LlmExecutionLogs
                .AsNoTracking()
                .Where(l => l.HistoryId == id);

            if (taskType.HasValue)
            {
                query = query.Where(l => l.TaskType == taskType.Value);
            }

            return await query.AnyAsync();
        });
    }

    /// <summary>
    /// 指定履歴におけるタスク種別ごとのログ件数を取得
    /// </summary>
    public Task<Dictionary<TaskType, int>> GetLogCountsPerTaskAsync(Guid id) =>
        RunInLockAsync(async (dbContext) =>
        {
            return await dbContext.LlmExecutionLogs
                .AsNoTracking()
                .Where(l => l.HistoryId == id)
                .GroupBy(l => l.TaskType)
                .Select(g => new { TaskType = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.TaskType, x => x.Count);
        });
}