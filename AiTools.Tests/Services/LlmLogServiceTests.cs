namespace AiTools.Tests.Services;

public class LlmLogServiceTests
{
    private static async Task SeedHistoryAsync(TestSqliteDatabase testDb, Guid historyId)
    {
        await using var db = testDb.CreateContext();
        db.Histories.Add(new History { Id = historyId, Title = "Test History", Page = AppPage.Yahoo });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task LogAsync_SkipsWhenKeyIsNull()
    {
        using var testDb = new TestSqliteDatabase();
        var service = new LlmLogService(testDb.Dependencies);
        bool notified = false;
        service.OnLogAdded += _ => { notified = true; return Task.CompletedTask; };

        var context = new LlmLogContext(
            new TextGenerationRequest { Key = null, ModelName = "m1" },
            ElapsedMilliseconds: 100,
            AttemptNumber: 1,
            MaxAttempts: 1,
            ResponseText: "ok");

        await service.LogAsync(context, isSuccess: true);

        Assert.Empty(await service.GetLatestLogsAsync(10));
        Assert.False(notified);
    }

    [Fact]
    public async Task LogAsync_Success_PersistsAllFieldsAndNotifiesSubscribers()
    {
        using var testDb = new TestSqliteDatabase();
        var service = new LlmLogService(testDb.Dependencies);
        var historyId = Guid.NewGuid();
        await SeedHistoryAsync(testDb, historyId);

        LlmLogDto? notifiedLog = null;
        service.OnLogAdded += log => { notifiedLog = log; return Task.CompletedTask; };

        var key = new WorkflowKey(historyId, TaskType.Summary, AppPage.Yahoo);
        var request = new TextGenerationRequest
        {
            Key = key,
            ProviderType = AiProviderType.OpenRouter,
            ModelName = "model-a",
            SystemPrompt = "sys-prompt",
            ChatHistory =
            [
                new ChatTurn(ChatRole.User, "first user"),
                new ChatTurn(ChatRole.Model, "model reply"),
                new ChatTurn(ChatRole.User, "latest user")
            ]
        };

        var context = new LlmLogContext(
            request,
            ElapsedMilliseconds: 500,
            AttemptNumber: 2,
            MaxAttempts: 3,
            ResponseText: "final answer",
            Thought: "reasoning");

        await service.LogAsync(context, isSuccess: true);

        var saved = Assert.Single(await service.GetLogsAsync(historyId, TaskType.Summary));
        Assert.Equal(saved.Id, notifiedLog?.Id);
        Assert.Equal(historyId, saved.HistoryId);
        Assert.Equal(TaskType.Summary, saved.TaskType);
        Assert.Equal(AiProviderType.OpenRouter, saved.ProviderType);
        Assert.Equal("model-a", saved.ModelName);
        Assert.Equal("sys-prompt", saved.SystemPrompt);
        Assert.Equal("latest user", saved.UserPrompt);
        Assert.Equal("final answer", saved.OutputText);
        Assert.Equal("reasoning", saved.Thought);
        Assert.Equal(2, saved.AttemptNumber);
        Assert.Equal(3, saved.MaxAttempts);
        Assert.Equal(500, saved.ElapsedMilliseconds);
        Assert.True(saved.IsSuccess);
        Assert.Null(saved.ErrorMessage);
    }

    [Fact]
    public async Task LogAsync_Failure_ClearsOutputTextAndRecordsException()
    {
        using var testDb = new TestSqliteDatabase();
        var service = new LlmLogService(testDb.Dependencies);
        var historyId = Guid.NewGuid();
        await SeedHistoryAsync(testDb, historyId);

        var key = new WorkflowKey(historyId, TaskType.Podcast, AppPage.YouTube);
        var context = new LlmLogContext(
            new TextGenerationRequest { Key = key, ModelName = "m1" },
            ElapsedMilliseconds: 250,
            AttemptNumber: 1,
            MaxAttempts: 2,
            ResponseText: "partial",
            Exception: new InvalidOperationException("boom"));

        await service.LogAsync(context, isSuccess: false);

        var saved = Assert.Single(await service.GetLogsAsync(historyId, TaskType.Podcast));
        Assert.False(saved.IsSuccess);
        Assert.Equal(string.Empty, saved.OutputText);
        Assert.Contains("boom", saved.ErrorMessage);
    }

    [Fact]
    public async Task LogExternalImportAsync_SavesNullProviderAndNotifies()
    {
        using var testDb = new TestSqliteDatabase();
        var service = new LlmLogService(testDb.Dependencies);
        var historyId = Guid.NewGuid();
        await SeedHistoryAsync(testDb, historyId);

        LlmLogDto? notifiedLog = null;
        service.OnLogAdded += log => { notifiedLog = log; return Task.CompletedTask; };

        var key = new WorkflowKey(historyId, TaskType.CommentAnalysis, AppPage.Yahoo);
        await service.LogExternalImportAsync(key, "imported output");

        var saved = Assert.Single(await service.GetLogsAsync(historyId, TaskType.CommentAnalysis));
        Assert.Equal(saved.Id, notifiedLog?.Id);
        Assert.Null(saved.ProviderType);
        Assert.Null(saved.ModelName);
        Assert.Equal("imported output", saved.OutputText);
        Assert.True(saved.IsSuccess);
    }

    [Fact]
    public async Task SaveLogAsync_SwallowsDbExceptionsAndDoesNotNotify()
    {
        using var testDb = new TestSqliteDatabase();
        var service = new LlmLogService(testDb.Dependencies);
        bool notified = false;
        service.OnLogAdded += _ => { notified = true; return Task.CompletedTask; };

        // 存在しない履歴IDにより外部キー制約違反を発生させる
        var key = new WorkflowKey(Guid.NewGuid(), TaskType.Summary, AppPage.Yahoo);
        await service.LogExternalImportAsync(key, "text");

        Assert.False(notified);
        Assert.Empty(await service.GetLatestLogsAsync(10));
    }

    [Fact]
    public async Task QueryMethods_OrderNewestFirstRespectCountAndAggregatePerTask()
    {
        using var testDb = new TestSqliteDatabase();
        var service = new LlmLogService(testDb.Dependencies);
        var h1 = Guid.NewGuid();
        var h2 = Guid.NewGuid();
        await SeedHistoryAsync(testDb, h1);
        await SeedHistoryAsync(testDb, h2);

        Assert.False(await service.HasLogsAsync(h1));
        Assert.Empty(await service.GetLogCountsPerTaskAsync(h1));

        await service.LogExternalImportAsync(new WorkflowKey(h1, TaskType.Summary, AppPage.Yahoo), "first");
        await Task.Delay(15, TestContext.Current.CancellationToken);
        await service.LogExternalImportAsync(new WorkflowKey(h1, TaskType.Summary, AppPage.Yahoo), "second");
        await Task.Delay(15, TestContext.Current.CancellationToken);
        await service.LogExternalImportAsync(new WorkflowKey(h2, TaskType.Podcast, AppPage.YouTube), "podcast");

        var summaryLogs = await service.GetLogsAsync(h1, TaskType.Summary);
        Assert.Equal(["second", "first"], summaryLogs.Select(l => l.OutputText));

        var latest = await service.GetLatestLogsAsync(2);
        Assert.Equal(["podcast", "second"], latest.Select(l => l.OutputText));

        Assert.True(await service.HasLogsAsync(h1));
        Assert.True(await service.HasLogsAsync(h1, TaskType.Summary));
        Assert.False(await service.HasLogsAsync(h1, TaskType.CommentAnalysis));
        Assert.False(await service.HasLogsAsync(Guid.NewGuid()));

        var counts = await service.GetLogCountsPerTaskAsync(h1);
        Assert.Equal(2, counts[TaskType.Summary]);
        Assert.False(counts.ContainsKey(TaskType.Podcast));
    }
}
