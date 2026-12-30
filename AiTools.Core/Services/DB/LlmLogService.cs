namespace AiTools.Core.Services.DB;

/// <summary>
/// LLM実行ログの記録・取得・通知を管理するサービスインターフェース
/// </summary>
public interface ILlmLogService
{
    event Func<LlmLogDto, Task>? OnLogAdded;

    Task LogAsync(LlmLogContext context, bool isSuccess);
    Task LogExternalImportAsync(WorkflowKey key, string outputText);
    Task<List<LlmLogDto>> GetLogsAsync(Guid id, TaskType taskType);
    Task<List<LlmLogDto>> GetLatestLogsAsync(int count);
    Task<bool> HasLogsAsync(Guid id, TaskType? taskType = null);
    Task<Dictionary<TaskType, int>> GetLogCountsPerTaskAsync(Guid id);
}

/// <summary>
/// LLM実行ログの記録・取得・通知サービス実装
/// </summary>
public class LlmLogService(DbServiceDependencies db) : BaseDbService(db), ILlmLogService
{
    public event Func<LlmLogDto, Task>? OnLogAdded;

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
        l.ErrorMessage
    );

    public async Task LogAsync(LlmLogContext context, bool isSuccess)
    {
        if (context.Request.Key is null)
        {
            return;
        }

        var log = new LlmLogDto(
            Id: Guid.NewGuid(),
            HistoryId: context.Request.Key.Id,
            TaskType: context.Request.Key.TaskType,
            ProviderType: context.Request.ProviderType,
            ModelName: context.Request.ModelName,
            SystemPrompt: context.Request.SystemPrompt,
            UserPrompt: context.Request.ChatHistory.LastOrDefault(c => c.Role == ChatRole.User)?.Message ?? string.Empty,
            OutputText: isSuccess ? (context.ResponseText ?? string.Empty) : string.Empty,
            Thought: context.Thought,
            AttemptNumber: context.AttemptNumber,
            MaxAttempts: context.MaxAttempts,
            ElapsedMilliseconds: context.ElapsedMilliseconds,
            ExecutedAt: DateTime.Now,
            IsSuccess: isSuccess,
            ErrorMessage: isSuccess ? null : context.Exception?.ToString()
        );

        await SaveLogAsync(log);
    }

    public async Task LogExternalImportAsync(WorkflowKey key, string outputText)
    {
        var log = new LlmLogDto(
            Id: Guid.NewGuid(),
            HistoryId: key.Id,
            TaskType: key.TaskType,
            ProviderType: null,
            ModelName: null,
            SystemPrompt: null,
            UserPrompt: string.Empty,
            OutputText: outputText,
            Thought: null,
            AttemptNumber: null,
            MaxAttempts: null,
            ElapsedMilliseconds: null,
            ExecutedAt: DateTime.Now,
            IsSuccess: true,
            ErrorMessage: null
        );

        await SaveLogAsync(log);
    }

    public Task<List<LlmLogDto>> GetLogsAsync(Guid id, TaskType taskType) =>
        RunInLockAsync(async dbContext =>
            await dbContext.LlmExecutionLogs
                .AsNoTracking()
                .Where(l => l.HistoryId == id && l.TaskType == taskType)
                .OrderByDescending(l => l.ExecutedAt)
                .Select(ProjectToDto)
                .ToListAsync());

    public Task<List<LlmLogDto>> GetLatestLogsAsync(int count) =>
        RunInLockAsync(async dbContext =>
            await dbContext.LlmExecutionLogs
                .AsNoTracking()
                .OrderByDescending(l => l.ExecutedAt)
                .Take(count)
                .Select(ProjectToDto)
                .ToListAsync());

    public Task<bool> HasLogsAsync(Guid id, TaskType? taskType = null) =>
        RunInLockAsync(async dbContext =>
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

    public Task<Dictionary<TaskType, int>> GetLogCountsPerTaskAsync(Guid id) =>
        RunInLockAsync(async dbContext =>
            await dbContext.LlmExecutionLogs
                .AsNoTracking()
                .Where(l => l.HistoryId == id)
                .GroupBy(l => l.TaskType)
                .Select(g => new { TaskType = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.TaskType, x => x.Count));

    private async Task SaveLogAsync(LlmLogDto log)
    {
        try
        {
            await RunInLockAsync(async dbContext =>
            {
                dbContext.LlmExecutionLogs.Add(new LlmExecutionLog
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
                    ErrorMessage = log.ErrorMessage
                });
                await dbContext.SaveChangesAsync();
            });

            await OnLogAdded.InvokeEventSafelyAsync(log);
        }
        catch (Exception ex)
        {
            // ログ保存失敗で本来の生成・取り込み処理を止めない
            AppLog.Warning(ex, "LLM実行ログのDB保存に失敗しました。");
        }
    }
}
