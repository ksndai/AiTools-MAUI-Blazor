namespace AiTools.Tests.Services;

public class HistoryServiceTests
{
    [Fact]
    public async Task AddHistoryAsync_InsertsAndUpdatesHistory_AndRemovesObsoleteAudioCaches()
    {
        using var testDb = new TestSqliteDatabase();
        var historyService = new HistoryService(testDb.Dependencies);
        var audioService = new AudioCacheService(testDb.Dependencies);

        var historyId = Guid.NewGuid();
        var audioId1 = Guid.NewGuid();
        var audioId2 = Guid.NewGuid();
        var podcastAudioId = Guid.NewGuid();
        var createdAt = new DateTime(2026, 1, 10, 9, 0, 0);

        var initialEntry = new History
        {
            Id = historyId,
            Title = "Initial Title",
            Content = "Initial Content",
            Summary = "Initial Summary",
            Page = AppPage.Yahoo,
            OriginalUrl = "https://news.yahoo.co.jp/articles/initial",
            CreatedAt = createdAt,
            Comments =
            [
                new Comment
                {
                    Text = "Root 1",
                    OrderIndex = 0,
                    HistoryId = historyId,
                    Replies =
                    [
                        new Comment { Text = "Reply 1-1", OrderIndex = 0, HistoryId = historyId }
                    ]
                }
            ],
            PodcastDialogues =
            [
                new PodcastDialogue { Speaker = Speaker.Female, Text = "Hello", OrderIndex = 0, CreatedAt = createdAt }
            ]
        };

        var removedOnInsert = await historyService.AddHistoryAsync(
            initialEntry,
            new Dictionary<TaskType, Guid>());
        Assert.Empty(removedOnInsert);

        await audioService.UpsertAudioEntryAsync(audioId1, historyId, TaskType.SummaryAudio, TimeSpan.FromSeconds(10));
        await audioService.UpsertAudioEntryAsync(podcastAudioId, historyId, TaskType.PodcastAudio, TimeSpan.FromSeconds(15));

        var loaded = await historyService.GetHistoryByIdAsync(historyId);
        Assert.NotNull(loaded);
        Assert.Equal("Initial Title", loaded!.Title);
        Assert.Equal(createdAt, loaded.CreatedAt);
        Assert.Equal(2, loaded.Comments.Count);
        Assert.Single(loaded.PodcastDialogues);
        Assert.Equal(2, loaded.AudioCaches.Count);

        // 既存履歴の更新（CreatedAt 維持・コメント/対話更新・SummaryAudio差し替え＆PodcastAudio除外により両方削除される）
        var updatedEntry = new History
        {
            Id = historyId,
            Title = "Updated Title",
            Content = "Updated Content",
            Summary = "Updated Summary",
            Page = AppPage.Yahoo,
            OriginalUrl = "https://news.yahoo.co.jp/articles/initial",
            CreatedAt = createdAt.AddDays(5),
            Comments =
            [
                new Comment { Text = "New Root", OrderIndex = 0, HistoryId = historyId }
            ],
            PodcastDialogues =
            [
                new PodcastDialogue { Speaker = Speaker.Male, Text = "Updated 1", OrderIndex = 0, CreatedAt = createdAt },
                new PodcastDialogue { Speaker = Speaker.Female, Text = "Updated 2", OrderIndex = 1, CreatedAt = createdAt }
            ]
        };

        var removedOnUpdate = await historyService.AddHistoryAsync(
            updatedEntry,
            new Dictionary<TaskType, Guid> { [TaskType.SummaryAudio] = audioId2 });

        Assert.Equal(2, removedOnUpdate.Count);
        Assert.Contains(audioId1, removedOnUpdate);
        Assert.Contains(podcastAudioId, removedOnUpdate);

        await audioService.UpsertAudioEntryAsync(audioId2, historyId, TaskType.SummaryAudio, TimeSpan.FromSeconds(20));

        var reloaded = await historyService.GetHistoryByIdAsync(historyId);
        Assert.NotNull(reloaded);
        Assert.Equal("Updated Title", reloaded!.Title);
        Assert.Equal("Updated Summary", reloaded.Summary);
        Assert.Equal(createdAt, reloaded.CreatedAt);
        Assert.Equal("New Root", Assert.Single(reloaded.Comments).Text);
        Assert.Equal(2, reloaded.PodcastDialogues.Count);
        var activeAudio = Assert.Single(reloaded.AudioCaches);
        Assert.Equal(audioId2, activeAudio.Id);
        Assert.Equal(TaskType.SummaryAudio, activeAudio.TaskType);
    }

    [Fact]
    public async Task AddHistoryAsync_InsertsAndUpdatesSpeechHistory_AndReplacesOldAudio()
    {
        using var testDb = new TestSqliteDatabase();
        var historyService = new HistoryService(testDb.Dependencies);
        var audioService = new AudioCacheService(testDb.Dependencies);

        var historyId = Guid.NewGuid();
        var audioId1 = Guid.NewGuid();
        var audioId2 = Guid.NewGuid();

        await historyService.AddHistoryAsync(
            new History
            {
                Id = historyId,
                Title = "Speech 1",
                Content = "Hello Speech",
                Page = AppPage.Speech
            },
            new Dictionary<TaskType, Guid> { [TaskType.SpeechAudio] = audioId1 });
        await audioService.UpsertAudioEntryAsync(audioId1, historyId, TaskType.SpeechAudio, TimeSpan.FromSeconds(5));

        var first = await historyService.GetHistoryByIdAsync(historyId);
        Assert.NotNull(first);
        Assert.Equal(AppPage.Speech, first!.Page);
        Assert.Equal("Speech 1", first.Title);
        Assert.Equal("Hello Speech", first.Content);
        Assert.Equal(audioId1, Assert.Single(first.AudioCaches).Id);

        var removed = await historyService.AddHistoryAsync(
            new History
            {
                Id = historyId,
                Title = "Speech 2",
                Content = "Updated Speech",
                Page = AppPage.Speech
            },
            new Dictionary<TaskType, Guid> { [TaskType.SpeechAudio] = audioId2 });
        Assert.Equal([audioId1], removed);

        await audioService.UpsertAudioEntryAsync(audioId2, historyId, TaskType.SpeechAudio, TimeSpan.FromSeconds(8));

        var updated = await historyService.GetHistoryByIdAsync(historyId);
        Assert.NotNull(updated);
        Assert.Equal("Speech 2", updated!.Title);
        Assert.Equal("Updated Speech", updated.Content);
        Assert.Equal(audioId2, Assert.Single(updated.AudioCaches).Id);
    }

    [Fact]
    public async Task GetHistoryCountAsync_And_GetHistoriesPagedAsync_FilterOrderAndComputeMetadata()
    {
        using var testDb = new TestSqliteDatabase();
        var service = new HistoryService(testDb.Dependencies);

        var t1 = new DateTime(2026, 1, 1, 10, 0, 0);
        var t2 = new DateTime(2026, 1, 2, 10, 0, 0);
        var t3 = new DateTime(2026, 1, 3, 10, 0, 0);

        var h1 = Guid.NewGuid();
        var h2 = Guid.NewGuid();
        var h3 = Guid.NewGuid();
        var aSummary = Guid.NewGuid();
        var aPodcast = Guid.NewGuid();

        await using (var db = testDb.CreateContext())
        {
            db.Histories.AddRange(
                new History { Id = h1, Title = "Empty Yahoo", Page = AppPage.Yahoo, CreatedAt = t1 },
                new History
                {
                    Id = h2,
                    Title = "Rich YouTube",
                    Page = AppPage.YouTube,
                    Summary = "Sum",
                    OriginalUrl = "https://youtu.be/abc",
                    CreatedAt = t2,
                    AudioCaches =
                    [
                        new AudioCache { Id = aPodcast, HistoryId = h2, TaskType = TaskType.PodcastAudio, CreatedAt = t2, Duration = TimeSpan.FromSeconds(10) },
                        new AudioCache { Id = aSummary, HistoryId = h2, TaskType = TaskType.SummaryAudio, CreatedAt = t2, Duration = TimeSpan.FromSeconds(10) }
                    ],
                    LlmExecutionLogs =
                    [
                        new LlmExecutionLog { Id = Guid.NewGuid(), HistoryId = h2, TaskType = TaskType.Podcast, ProviderType = AiProviderType.Gemini, ModelName = "gemini-old", ExecutedAt = t2.AddMinutes(1) },
                        new LlmExecutionLog { Id = Guid.NewGuid(), HistoryId = h2, TaskType = TaskType.Summary, ProviderType = AiProviderType.OpenRouter, ModelName = "or-latest", ExecutedAt = t2.AddMinutes(5) },
                        // 外部取り込みログ（ProviderType == null）は最新AIモデル表示対象外
                        new LlmExecutionLog { Id = Guid.NewGuid(), HistoryId = h2, TaskType = TaskType.Summary, ProviderType = null, ModelName = null, ExecutedAt = t2.AddMinutes(10) }
                    ]
                },
                new History { Id = h3, Title = "Speech Latest", Page = AppPage.Speech, CreatedAt = t3, Summary = "" });

            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        Assert.Equal(3, await service.GetHistoryCountAsync());
        Assert.Equal(1, await service.GetHistoryCountAsync(AppPage.Yahoo));
        Assert.Equal(1, await service.GetHistoryCountAsync(AppPage.YouTube));

        var allPaged = await service.GetHistoriesPagedAsync(0, 10);
        Assert.Equal([h3, h2, h1], allPaged.Select(x => x.Id));

        var rich = allPaged[1];
        Assert.Equal("or-latest", rich.ModelName);
        Assert.Equal(AiProviderType.OpenRouter, rich.ProviderType);
        Assert.Equal([TaskType.Summary, TaskType.Podcast], rich.LlmLogTypes);
        Assert.Equal([TaskType.SummaryAudio, TaskType.PodcastAudio], rich.AudioTypes);
        Assert.True(rich.HasResult);

        var empty = allPaged[2];
        Assert.False(empty.HasResult);
        Assert.Null(empty.ModelName);

        var pagedSlice = await service.GetHistoriesPagedAsync(1, 1);
        Assert.Equal(h2, Assert.Single(pagedSlice).Id);

        var ytOnly = await service.GetHistoriesPagedAsync(0, 10, AppPage.YouTube);
        Assert.Equal(h2, Assert.Single(ytOnly).Id);
    }

    [Fact]
    public async Task GetUrlStatusesAsync_HandlesEmptyInput_Deduplicates_AndReturnsLatestPerUrl()
    {
        using var testDb = new TestSqliteDatabase();
        var service = new HistoryService(testDb.Dependencies);

        Assert.Empty(await service.GetUrlStatusesAsync(["", null!]));

        var olderId = Guid.NewGuid();
        var newerId = Guid.NewGuid();
        var noResultId = Guid.NewGuid();

        await using (var db = testDb.CreateContext())
        {
            db.Histories.AddRange(
                new History { Id = olderId, OriginalUrl = "https://example.com/a", Summary = "Old", CreatedAt = new DateTime(2026, 1, 1) },
                new History { Id = newerId, OriginalUrl = "https://example.com/a", Summary = "", CreatedAt = new DateTime(2026, 1, 2) },
                new History { Id = noResultId, OriginalUrl = "https://example.com/b", CommentAnalysis = "Has analysis", CreatedAt = new DateTime(2026, 1, 1) });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var statuses = await service.GetUrlStatusesAsync(["https://example.com/a", "https://example.com/a", "https://example.com/b", "https://example.com/missing", ""]);

        Assert.Equal(2, statuses.Count);
        Assert.Equal(new UrlHistoryStatus(newerId, false), statuses["https://example.com/a"]);
        Assert.Equal(new UrlHistoryStatus(noResultId, true), statuses["https://example.com/b"]);
    }

    [Fact]
    public async Task DeleteOperations_ViaHistoryService_DelegateProperly()
    {
        using var testDb = new TestSqliteDatabase();
        var service = new HistoryService(testDb.Dependencies);

        var now = new DateTime(2026, 3, 10);
        var emptyId = Guid.NewGuid();
        var expiredId = Guid.NewGuid();
        var keptId = Guid.NewGuid();
        var expiredAudioId = Guid.NewGuid();

        await using (var db = testDb.CreateContext())
        {
            db.Histories.AddRange(
                new History { Id = emptyId, Title = "Empty", CreatedAt = now },
                new History
                {
                    Id = expiredId,
                    Title = "Old",
                    Summary = "S",
                    CreatedAt = now.AddDays(-10),
                    AudioCaches = [new AudioCache { Id = expiredAudioId, HistoryId = expiredId, TaskType = TaskType.SummaryAudio, CreatedAt = now.AddDays(-10), Duration = TimeSpan.FromSeconds(3) }]
                },
                new History { Id = keptId, Title = "New", Summary = "S", CreatedAt = now });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var deletedEmpty = await service.DeleteEmptyHistoriesAsync();
        Assert.Equal([emptyId], deletedEmpty);

        var (deletedExpired, deletedAudio) = await service.DeleteExpiredHistoriesAsync(now.AddDays(-5));
        Assert.Equal([expiredId], deletedExpired);
        Assert.Equal([expiredAudioId], deletedAudio);

        Assert.Equal(1, await service.GetHistoryCountAsync());

        await service.DeleteAllHistoriesAsync();
        Assert.Equal(0, await service.GetHistoryCountAsync());
    }
}
