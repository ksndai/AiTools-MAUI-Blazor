namespace AiTools.Services;

/// <summary>
/// LLM関連の実行ログ永続化処理を規定するインターフェース
/// </summary>
public interface ILlmLoggingService
{
    /// <summary>
    /// LLM実行ログの追加イベント
    /// </summary>
    event Func<LlmLogDto, Task>? OnLogAdded;

    /// <summary>
    /// LLM実行結果のログ保存処理
    /// </summary>
    Task LogAsync(LlmLogContext context, bool isSuccess);

    /// <summary>
    /// 外部AI取り込み結果のログ保存処理
    /// </summary>
    Task LogExternalImportAsync(WorkflowKey key, string outputText);
}

/// <summary>
/// LLM実行ログのデータベース永続化サービス
/// </summary>
public class LlmLoggingService(
    ILlmLogDbService llmLogDbService,
    ILogger<LlmLoggingService> logger) : ILlmLoggingService
{
    /// <summary>
    /// LLM実行ログの追加イベント
    /// </summary>
    public event Func<LlmLogDto, Task>? OnLogAdded;

    /// <summary>
    /// LLM実行結果のログ保存処理
    /// </summary>
    public async Task LogAsync(LlmLogContext context, bool isSuccess)
    {
        if (context.Request.Key is null)
        {
            return;
        }

        var logEntity = CreateLogDto(context, isSuccess);
        await SaveLogAsync(logEntity);
    }

    /// <summary>
    /// 外部AI取り込み結果のログ保存処理
    /// </summary>
    public async Task LogExternalImportAsync(WorkflowKey key, string outputText)
    {
        var logEntity = new LlmLogDto(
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

        await SaveLogAsync(logEntity);
    }

    /// <summary>
    /// ログのDB保存および追加通知処理
    /// </summary>
    private async Task SaveLogAsync(LlmLogDto logEntity)
    {
        try
        {
            await llmLogDbService.AddLogAsync(logEntity);
            await OnLogAdded.InvokeEventSafelyAsync(logEntity);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "LLM実行ログのDB保存に失敗しました。");
        }
    }

    /// <summary>
    /// 共通のログDTO生成処理
    /// </summary>
    private static LlmLogDto CreateLogDto(LlmLogContext context, bool isSuccess)
    {
        return new LlmLogDto(
            Id: Guid.NewGuid(),
            HistoryId: context.Request.Key!.Id,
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
            ErrorMessage: isSuccess ? null : context.Exception?.ToString(),
            RawRequestJson: context.RawRequestJson,
            RawResponseJson: context.RawResponseJson
        );
    }
}