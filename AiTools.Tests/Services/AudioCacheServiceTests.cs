using Microsoft.EntityFrameworkCore;

namespace AiTools.Tests.Services;

public class AudioCacheServiceTests
{
    [Fact]
    public async Task UpsertAudioEntryAsync_InsertsUpdatesAndReplacesExistingTaskAudio()
    {
        var ct = TestContext.Current.CancellationToken;
        using var testDb = new TestSqliteDatabase();
        var service = new AudioCacheService(testDb.Dependencies);

        var historyId = Guid.NewGuid();
        await using (var db = testDb.CreateContext())
        {
            db.Histories.Add(new History { Id = historyId, Title = "Test", Page = AppPage.Yahoo });
            await db.SaveChangesAsync(ct);
        }

        // 新規登録
        var audioId1 = Guid.NewGuid();
        var replaced1 = await service.UpsertAudioEntryAsync(audioId1, historyId, TaskType.SummaryAudio, TimeSpan.FromSeconds(12));
        Assert.Null(replaced1);

        DateTime firstCreatedAt;
        await using (var db = testDb.CreateContext())
        {
            var entry = await db.AudioCaches.FindAsync([audioId1], ct);
            Assert.NotNull(entry);
            Assert.Equal(historyId, entry!.HistoryId);
            Assert.Equal(TaskType.SummaryAudio, entry.TaskType);
            Assert.Equal(TimeSpan.FromSeconds(12), entry.Duration);
            firstCreatedAt = entry.CreatedAt;
        }

        // 同一IDの上書き更新
        var replacedSame = await service.UpsertAudioEntryAsync(audioId1, historyId, TaskType.SummaryAudio, TimeSpan.FromSeconds(45));
        Assert.Null(replacedSame);

        await using (var db = testDb.CreateContext())
        {
            var entry = Assert.Single(await db.AudioCaches.ToListAsync(ct));
            Assert.Equal(audioId1, entry.Id);
            Assert.Equal(TimeSpan.FromSeconds(45), entry.Duration);
            Assert.True(entry.CreatedAt >= firstCreatedAt);
        }

        // 同一(HistoryId, TaskType)へ別IDを登録すると旧レコードを削除して旧IDを返す
        var audioId2 = Guid.NewGuid();
        var replacedOld = await service.UpsertAudioEntryAsync(audioId2, historyId, TaskType.SummaryAudio, TimeSpan.FromSeconds(30));
        Assert.Equal(audioId1, replacedOld);

        await using (var db = testDb.CreateContext())
        {
            var entry = Assert.Single(await db.AudioCaches.ToListAsync(ct));
            Assert.Equal(audioId2, entry.Id);
            Assert.Equal(TimeSpan.FromSeconds(30), entry.Duration);
        }
    }

    [Fact]
    public async Task DeleteAudioFileAsync_RemovesEntry_AndIgnoresMissingId()
    {
        var ct = TestContext.Current.CancellationToken;
        using var testDb = new TestSqliteDatabase();
        var service = new AudioCacheService(testDb.Dependencies);

        var historyId = Guid.NewGuid();
        var audioId1 = Guid.NewGuid();
        var audioId2 = Guid.NewGuid();

        await using (var db = testDb.CreateContext())
        {
            db.Histories.Add(new History { Id = historyId, Title = "Test", Page = AppPage.Yahoo });
            db.AudioCaches.AddRange(
                new AudioCache { Id = audioId1, HistoryId = historyId, TaskType = TaskType.SummaryAudio, CreatedAt = DateTime.Now, Duration = TimeSpan.FromSeconds(10) },
                new AudioCache { Id = audioId2, HistoryId = historyId, TaskType = TaskType.PodcastAudio, CreatedAt = DateTime.Now, Duration = TimeSpan.FromSeconds(20) });
            await db.SaveChangesAsync(ct);
        }

        // 存在しないIDでも例外にならない
        await service.DeleteAudioFileAsync(Guid.NewGuid());

        await service.DeleteAudioFileAsync(audioId1);

        await using (var db = testDb.CreateContext())
        {
            var remainingCaches = await db.AudioCaches.Select(c => c.Id).ToListAsync(ct);
            Assert.Equal([audioId2], remainingCaches);
        }
    }

    [Fact]
    public async Task DeleteAudioFilesAsync_BatchRemovesMatchingEntries_AndHandlesEmptyOrMissingIds()
    {
        var ct = TestContext.Current.CancellationToken;
        using var testDb = new TestSqliteDatabase();
        var service = new AudioCacheService(testDb.Dependencies);

        var historyId = Guid.NewGuid();
        var audioId1 = Guid.NewGuid();
        var audioId2 = Guid.NewGuid();
        var audioId3 = Guid.NewGuid();

        await using (var db = testDb.CreateContext())
        {
            db.Histories.Add(new History { Id = historyId, Title = "Test", Page = AppPage.Yahoo });
            db.AudioCaches.AddRange(
                new AudioCache { Id = audioId1, HistoryId = historyId, TaskType = TaskType.SummaryAudio, CreatedAt = DateTime.Now, Duration = TimeSpan.FromSeconds(10) },
                new AudioCache { Id = audioId2, HistoryId = historyId, TaskType = TaskType.CommentAnalysisAudio, CreatedAt = DateTime.Now, Duration = TimeSpan.FromSeconds(15) },
                new AudioCache { Id = audioId3, HistoryId = historyId, TaskType = TaskType.PodcastAudio, CreatedAt = DateTime.Now, Duration = TimeSpan.FromSeconds(20) });
            await db.SaveChangesAsync(ct);
        }

        Assert.Equal(0, await service.DeleteAudioFilesAsync([]));

        int deleted = await service.DeleteAudioFilesAsync([audioId1, audioId3, Guid.NewGuid()]);
        Assert.Equal(2, deleted);

        await using (var db = testDb.CreateContext())
        {
            var remainingCaches = await db.AudioCaches.Select(c => c.Id).ToListAsync(ct);
            Assert.Equal([audioId2], remainingCaches);
        }
    }

    [Fact]
    public async Task DeleteAllAudioFilesAsync_DeletesAllAudioCachesWhileKeepingHistories()
    {
        var ct = TestContext.Current.CancellationToken;
        using var testDb = new TestSqliteDatabase();
        var service = new AudioCacheService(testDb.Dependencies);

        var historyId = Guid.NewGuid();
        var audioId1 = Guid.NewGuid();
        var audioId2 = Guid.NewGuid();

        await using (var db = testDb.CreateContext())
        {
            db.Histories.Add(new History { Id = historyId, Title = "H1", Page = AppPage.YouTube });
            db.AudioCaches.AddRange(
                new AudioCache { Id = audioId1, HistoryId = historyId, TaskType = TaskType.SummaryAudio, CreatedAt = DateTime.Now, Duration = TimeSpan.FromSeconds(5) },
                new AudioCache { Id = audioId2, HistoryId = historyId, TaskType = TaskType.PodcastAudio, CreatedAt = DateTime.Now, Duration = TimeSpan.FromSeconds(10) });
            await db.SaveChangesAsync(ct);
        }

        await service.DeleteAllAudioFilesAsync();

        await using (var db = testDb.CreateContext())
        {
            Assert.Empty(await db.AudioCaches.ToListAsync(ct));
            Assert.Single(await db.Histories.ToListAsync(ct));
        }
    }

    [Fact]
    public async Task GetAudioCountAsync_And_GetAudioFilesPagedAsync_FilterSortAndProjectCorrectly()
    {
        var ct = TestContext.Current.CancellationToken;
        using var testDb = new TestSqliteDatabase();
        var service = new AudioCacheService(testDb.Dependencies);

        var yahooHistoryId = Guid.NewGuid();
        var youtubeHistoryId = Guid.NewGuid();
        var a1 = Guid.NewGuid();
        var a2 = Guid.NewGuid();
        var a3 = Guid.NewGuid();

        var t1 = new DateTime(2026, 1, 1, 10, 0, 0);
        var t2 = new DateTime(2026, 1, 2, 10, 0, 0);
        var t3 = new DateTime(2026, 1, 3, 10, 0, 0);

        await using (var db = testDb.CreateContext())
        {
            db.Histories.AddRange(
                new History { Id = yahooHistoryId, Title = "Yahoo記事", Page = AppPage.Yahoo },
                new History { Id = youtubeHistoryId, Title = "YouTube動画", Page = AppPage.YouTube });
            db.AudioCaches.AddRange(
                new AudioCache { Id = a1, HistoryId = yahooHistoryId, TaskType = TaskType.SummaryAudio, CreatedAt = t1, Duration = TimeSpan.FromSeconds(10) },
                new AudioCache { Id = a2, HistoryId = youtubeHistoryId, TaskType = TaskType.PodcastAudio, CreatedAt = t2, Duration = TimeSpan.FromSeconds(20) },
                new AudioCache { Id = a3, HistoryId = yahooHistoryId, TaskType = TaskType.CommentAnalysisAudio, CreatedAt = t3, Duration = TimeSpan.FromSeconds(30) });
            await db.SaveChangesAsync(ct);
        }

        // 件数取得（全体 / Pageフィルタ / HistoryIdフィルタ / 複合フィルタ）
        Assert.Equal(3, await service.GetAudioCountAsync());
        Assert.Equal(2, await service.GetAudioCountAsync(page: AppPage.Yahoo));
        Assert.Equal(1, await service.GetAudioCountAsync(page: AppPage.YouTube));
        Assert.Equal(2, await service.GetAudioCountAsync(id: yahooHistoryId));
        Assert.Equal(0, await service.GetAudioCountAsync(page: AppPage.YouTube, id: yahooHistoryId));

        // 全体取得は CreatedAt 降順 (a3 -> a2 -> a1)
        var allPaged = await service.GetAudioFilesPagedAsync(0, 10);
        Assert.Equal([a3, a2, a1], allPaged.Select(x => x.AudioId));

        // 射影フィールドの確認
        var newest = allPaged[0];
        Assert.Equal(a3, newest.AudioId);
        Assert.Equal(t3, newest.CreatedAt);
        Assert.Equal(TimeSpan.FromSeconds(30), newest.Duration);
        Assert.Equal(yahooHistoryId, newest.HistoryId);
        Assert.Equal("Yahoo記事", newest.Title);
        Assert.Equal(AppPage.Yahoo, newest.Page);
        Assert.Equal(TaskType.CommentAnalysisAudio, newest.TaskType);

        // ページング (Skip 1, Take 1 -> a2)
        var slice = await service.GetAudioFilesPagedAsync(1, 1);
        Assert.Equal([a2], slice.Select(x => x.AudioId));

        // フィルタ付きページング
        var yahooItems = await service.GetAudioFilesPagedAsync(0, 10, page: AppPage.Yahoo);
        Assert.Equal([a3, a1], yahooItems.Select(x => x.AudioId));

        var byHistoryId = await service.GetAudioFilesPagedAsync(0, 10, id: youtubeHistoryId);
        Assert.Equal([a2], byHistoryId.Select(x => x.AudioId));

        // 全有効ID取得
        var validIds = await service.GetValidAudioIdsAsync();
        Assert.Equal(3, validIds.Count);
        Assert.Contains(a1, validIds);
        Assert.Contains(a2, validIds);
        Assert.Contains(a3, validIds);
    }
}
