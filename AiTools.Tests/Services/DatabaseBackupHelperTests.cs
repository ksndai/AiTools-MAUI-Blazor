using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AiTools.Tests.Services;

public class DatabaseBackupHelperTests : IDisposable
{
    private readonly string _tempDir;

    public DatabaseBackupHelperTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"AiTools_DbBackupTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
        GC.SuppressFinalize(this);
    }

    private static DbContextOptions<AppDbContext> CreateFileOptions(string dbPath) =>
        new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={dbPath};Pooling=False")
            .AddInterceptors(SqlitePragmaConnectionInterceptor.Instance)
            .Options;

    [Fact]
    public async Task CreateSnapshotAsync_IncludesWalCommittedData_AndPassesValidation()
    {
        var ct = TestContext.Current.CancellationToken;
        string sourceDbPath = Path.Combine(_tempDir, "source.db3");
        string snapshotPath = Path.Combine(_tempDir, "snapshot.db3");

        var historyId = Guid.NewGuid();
        var audioId = Guid.NewGuid();
        HashSet<string> knownMigrations;

        await using (var db = new AppDbContext(CreateFileOptions(sourceDbPath)))
        {
            await db.Database.MigrateAsync(ct);
            await SqlitePragmas.ApplyStartupAsync(db, ct);

            db.Histories.Add(new History
            {
                Id = historyId,
                Title = "Backup Target",
                Summary = "Summary Text",
                Page = AppPage.Yahoo,
                AudioCaches =
                [
                    new AudioCache
                    {
                        Id = audioId,
                        HistoryId = historyId,
                        TaskType = TaskType.SummaryAudio,
                        CreatedAt = new DateTime(2026, 5, 1, 12, 0, 0),
                        Duration = TimeSpan.FromSeconds(42)
                    }
                ]
            });
            await db.SaveChangesAsync(ct);

            knownMigrations = db.Database.GetMigrations().ToHashSet(StringComparer.Ordinal);

            // WAL モード運用中の DB から単一スナップショットを作成
            await DatabaseBackupHelper.CreateSnapshotAsync(db, snapshotPath, ct);
        }

        // スナップショット単体で検証が通ること
        await DatabaseBackupHelper.ValidateBackupDatabaseAsync(snapshotPath, knownMigrations, ct);

        // スナップショット単体を開いて履歴と音声キャッシュが保持されていること
        await using (var restoredDb = new AppDbContext(CreateFileOptions(snapshotPath)))
        {
            var history = await restoredDb.Histories.Include(h => h.AudioCaches).SingleAsync(ct);
            Assert.Equal(historyId, history.Id);
            Assert.Equal("Backup Target", history.Title);
            Assert.Equal(audioId, Assert.Single(history.AudioCaches).Id);
        }
    }

    [Fact]
    public async Task ValidateBackupDatabaseAsync_ThrowsWhenFileIsNotSqlite()
    {
        var ct = TestContext.Current.CancellationToken;
        string invalidPath = Path.Combine(_tempDir, "not_sqlite.db3");
        await File.WriteAllTextAsync(invalidPath, "this is not a sqlite database", ct);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DatabaseBackupHelper.ValidateBackupDatabaseAsync(invalidPath, new HashSet<string>(), ct));
    }

    [Fact]
    public async Task ValidateBackupDatabaseAsync_ThrowsWhenHistoriesTableIsMissing()
    {
        var ct = TestContext.Current.CancellationToken;
        string unrelatedPath = Path.Combine(_tempDir, "unrelated.db3");

        await using (var conn = new SqliteConnection($"Data Source={unrelatedPath};Pooling=False"))
        {
            await conn.OpenAsync(ct);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "CREATE TABLE OtherTable (Id INTEGER PRIMARY KEY);";
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DatabaseBackupHelper.ValidateBackupDatabaseAsync(unrelatedPath, new HashSet<string>(), ct));
    }

    [Fact]
    public async Task ValidateBackupDatabaseAsync_ThrowsWhenBackupContainsUnknownFutureMigration()
    {
        var ct = TestContext.Current.CancellationToken;
        string futureDbPath = Path.Combine(_tempDir, "future.db3");
        HashSet<string> knownMigrations;

        await using (var db = new AppDbContext(CreateFileOptions(futureDbPath)))
        {
            await db.Database.MigrateAsync(ct);
            knownMigrations = db.Database.GetMigrations().ToHashSet(StringComparer.Ordinal);
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES ('20990101000000_FutureMigration', '11.0.0');",
                ct);
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DatabaseBackupHelper.ValidateBackupDatabaseAsync(futureDbPath, knownMigrations, ct));
    }

    [Fact]
    public async Task ValidateBackupDatabaseAsync_AllowsOlderMigrationSubset()
    {
        var ct = TestContext.Current.CancellationToken;
        string oldDbPath = Path.Combine(_tempDir, "older.db3");
        HashSet<string> knownMigrations;

        await using (var db = new AppDbContext(CreateFileOptions(oldDbPath)))
        {
            await db.Database.MigrateAsync(ct);
            // 具体的な旧マイグレーション名に依存させず、アプリ側が追加の既知マイグレーションを持つ状況を再現
            knownMigrations = db.Database.GetMigrations().ToHashSet(StringComparer.Ordinal);
            knownMigrations.Add("20990101000000_NextMigration");
        }

        await DatabaseBackupHelper.ValidateBackupDatabaseAsync(oldDbPath, knownMigrations, ct);
    }
}
