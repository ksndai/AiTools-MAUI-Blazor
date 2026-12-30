using Microsoft.EntityFrameworkCore;

namespace AiTools.Tests.Services;

public class HistoryDeletionOperationsTests
{
    private static History CreateHistory(
        Guid? id = null,
        DateTime? createdAt = null,
        string summary = "",
        string commentAnalysis = "")
    {
        return new History
        {
            Id = id ?? Guid.NewGuid(),
            Title = "Test History",
            Content = "Content",
            Summary = summary,
            CommentAnalysis = commentAnalysis,
            Page = AppPage.Yahoo,
            OriginalUrl = "https://example.com/news",
            CreatedAt = createdAt ?? DateTime.Now
        };
    }

    private static AudioCache CreateAudioCache(Guid historyId, TaskType taskType = TaskType.SummaryAudio, Guid? id = null)
    {
        return new AudioCache
        {
            Id = id ?? Guid.NewGuid(),
            HistoryId = historyId,
            TaskType = taskType,
            CreatedAt = DateTime.Now,
            Duration = TimeSpan.FromSeconds(10)
        };
    }

    [Fact]
    public async Task DeleteHistoryAsync_CascadesAudioCachesAndReturnsDeletedAudioIds()
    {
        var ct = TestContext.Current.CancellationToken;
        using var testDb = new TestSqliteDatabase();

        var targetHistory = CreateHistory(summary: "Summary A");
        var otherHistory = CreateHistory(summary: "Summary B");

        var summaryAudio = CreateAudioCache(targetHistory.Id, TaskType.SummaryAudio);
        var podcastAudio = CreateAudioCache(targetHistory.Id, TaskType.PodcastAudio);
        var otherAudio = CreateAudioCache(otherHistory.Id, TaskType.PodcastAudio);

        await using (var db = testDb.CreateContext())
        {
            db.Histories.AddRange(targetHistory, otherHistory);
            db.AudioCaches.AddRange(summaryAudio, podcastAudio, otherAudio);
            await db.SaveChangesAsync(ct);
        }

        List<Guid> deletedAudioIds;
        await using (var db = testDb.CreateContext())
        {
            deletedAudioIds = await HistoryDeletionOperations.DeleteHistoryAsync(db, targetHistory.Id);
        }

        Assert.Equal(2, deletedAudioIds.Count);
        Assert.Contains(summaryAudio.Id, deletedAudioIds);
        Assert.Contains(podcastAudio.Id, deletedAudioIds);
        Assert.DoesNotContain(otherAudio.Id, deletedAudioIds);

        await using (var verifyDb = testDb.CreateContext())
        {
            Assert.False(await verifyDb.Histories.AnyAsync(h => h.Id == targetHistory.Id, ct));
            Assert.True(await verifyDb.Histories.AnyAsync(h => h.Id == otherHistory.Id, ct));
            var remainingAudioIds = await verifyDb.AudioCaches.Select(a => a.Id).ToListAsync(ct);
            Assert.Equal([otherAudio.Id], remainingAudioIds);
        }
    }

    [Fact]
    public async Task DeleteHistoryAsync_ReturnsEmptyWhenHistoryDoesNotExist()
    {
        using var testDb = new TestSqliteDatabase();
        await using var db = testDb.CreateContext();

        var deletedAudioIds = await HistoryDeletionOperations.DeleteHistoryAsync(db, Guid.NewGuid());

        Assert.Empty(deletedAudioIds);
    }

    [Fact]
    public async Task DeleteEmptyHistoriesAsync_DeletesOnlyEmptyHistoriesAndProtectsExcludedIds()
    {
        var ct = TestContext.Current.CancellationToken;
        using var testDb = new TestSqliteDatabase();

        var emptyDeletable = CreateHistory();
        var emptyActiveWorkflow = CreateHistory();
        var withSummary = CreateHistory(summary: "has summary");
        var withAudio = CreateHistory();
        var audio = CreateAudioCache(withAudio.Id, TaskType.SummaryAudio);

        await using (var db = testDb.CreateContext())
        {
            db.Histories.AddRange(emptyDeletable, emptyActiveWorkflow, withSummary, withAudio);
            db.AudioCaches.Add(audio);
            await db.SaveChangesAsync(ct);
        }

        List<Guid> deletedIds;
        await using (var db = testDb.CreateContext())
        {
            deletedIds = await HistoryDeletionOperations.DeleteEmptyHistoriesAsync(db, [emptyActiveWorkflow.Id]);
        }

        Assert.Equal([emptyDeletable.Id], deletedIds);

        await using (var verifyDb = testDb.CreateContext())
        {
            var remainingIds = await verifyDb.Histories.Select(h => h.Id).ToListAsync(ct);
            Assert.Equal(3, remainingIds.Count);
            Assert.Contains(emptyActiveWorkflow.Id, remainingIds);
            Assert.Contains(withSummary.Id, remainingIds);
            Assert.Contains(withAudio.Id, remainingIds);
        }
    }

    [Fact]
    public async Task DeleteExpiredHistoriesAsync_ProtectsExcludedWorkflowsAndCascadesAudioCaches()
    {
        var ct = TestContext.Current.CancellationToken;
        using var testDb = new TestSqliteDatabase();

        var threshold = new DateTime(2026, 6, 1);
        var expiredDeletable = CreateHistory(createdAt: threshold.AddDays(-5), summary: "old");
        var expiredActiveWorkflow = CreateHistory(createdAt: threshold.AddDays(-3), summary: "old-active");
        var freshHistory = CreateHistory(createdAt: threshold.AddDays(1), summary: "new");

        var expiredAudio = CreateAudioCache(expiredDeletable.Id, TaskType.SummaryAudio);
        var activeWorkflowAudio = CreateAudioCache(expiredActiveWorkflow.Id, TaskType.SummaryAudio);
        var freshAudio = CreateAudioCache(freshHistory.Id, TaskType.PodcastAudio);

        await using (var db = testDb.CreateContext())
        {
            db.Histories.AddRange(expiredDeletable, expiredActiveWorkflow, freshHistory);
            db.AudioCaches.AddRange(expiredAudio, activeWorkflowAudio, freshAudio);
            await db.SaveChangesAsync(ct);
        }

        (List<Guid> deletedHistoryIds, List<Guid> deletedAudioIds) result;
        await using (var db = testDb.CreateContext())
        {
            result = await HistoryDeletionOperations.DeleteExpiredHistoriesAsync(db, threshold, [expiredActiveWorkflow.Id]);
        }

        Assert.Equal([expiredDeletable.Id], result.deletedHistoryIds);
        Assert.Equal([expiredAudio.Id], result.deletedAudioIds);

        await using (var verifyDb = testDb.CreateContext())
        {
            var remainingHistoryIds = await verifyDb.Histories.Select(h => h.Id).ToListAsync(ct);
            Assert.Equal(2, remainingHistoryIds.Count);
            Assert.Contains(expiredActiveWorkflow.Id, remainingHistoryIds);
            Assert.Contains(freshHistory.Id, remainingHistoryIds);

            var remainingAudioIds = await verifyDb.AudioCaches.Select(a => a.Id).ToListAsync(ct);
            Assert.Equal(2, remainingAudioIds.Count);
            Assert.Contains(activeWorkflowAudio.Id, remainingAudioIds);
            Assert.Contains(freshAudio.Id, remainingAudioIds);
        }
    }

    [Fact]
    public async Task DeleteAllHistoriesAsync_RemovesAllHistoriesAndCascadesAudioCaches()
    {
        var ct = TestContext.Current.CancellationToken;
        using var testDb = new TestSqliteDatabase();

        var history = CreateHistory(summary: "data");
        var audio = CreateAudioCache(history.Id, TaskType.SummaryAudio);

        await using (var db = testDb.CreateContext())
        {
            db.Histories.Add(history);
            db.AudioCaches.Add(audio);
            await db.SaveChangesAsync(ct);
        }

        await using (var db = testDb.CreateContext())
        {
            await HistoryDeletionOperations.DeleteAllHistoriesAsync(db);
        }

        await using (var verifyDb = testDb.CreateContext())
        {
            Assert.Equal(0, await verifyDb.Histories.CountAsync(ct));
            Assert.Equal(0, await verifyDb.AudioCaches.CountAsync(ct));
        }
    }
}
