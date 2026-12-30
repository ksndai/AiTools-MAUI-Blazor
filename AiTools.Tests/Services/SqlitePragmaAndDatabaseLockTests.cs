using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AiTools.Tests.Services;

public class SqlitePragmaAndDatabaseLockTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;

    public SqlitePragmaAndDatabaseLockTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"AiTools_SqliteTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _dbPath = Path.Combine(_tempDir, "test.db3");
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

    private sealed class TestDbContextFactory(DbContextOptions<AppDbContext> options) : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
    }

    private IDbContextFactory<AppDbContext> CreateFactory()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Filename={_dbPath}")
            .AddInterceptors(SqlitePragmaConnectionInterceptor.Instance)
            .Options;

        return new TestDbContextFactory(options);
    }

    private static async Task<long> QueryPragmaLongAsync(DbConnection connection, string pragmaName, CancellationToken ct)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $"PRAGMA {pragmaName};";
        var result = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt64(result);
    }

    [Fact]
    public async Task PragmaInterceptor_AppliesPerConnectionPragmas_AfterPoolClearOnAsyncOpen()
    {
        var ct = TestContext.Current.CancellationToken;
        var factory = CreateFactory();

        await using (var initialContext = await factory.CreateDbContextAsync(ct))
        {
            await initialContext.Database.EnsureCreatedAsync(ct);
        }

        // 接続プール解放後の新規物理接続でも per-connection PRAGMA が適用されること
        SqliteConnection.ClearAllPools();

        await using var freshContext = await factory.CreateDbContextAsync(ct);
        await freshContext.Database.OpenConnectionAsync(ct);
        var conn = freshContext.Database.GetDbConnection();

        Assert.Equal(1, await QueryPragmaLongAsync(conn, "foreign_keys", ct));
        Assert.Equal(5000, await QueryPragmaLongAsync(conn, "busy_timeout", ct));
        Assert.Equal(1, await QueryPragmaLongAsync(conn, "synchronous", ct));   // NORMAL = 1
        Assert.Equal(2, await QueryPragmaLongAsync(conn, "temp_store", ct));    // MEMORY = 2
    }

    [Fact]
    public async Task PragmaInterceptor_AppliesPerConnectionPragmas_OnSyncOpen()
    {
        var ct = TestContext.Current.CancellationToken;
        var factory = CreateFactory();

        await using var context = await factory.CreateDbContextAsync(ct);
        context.Database.OpenConnection();
        var conn = context.Database.GetDbConnection();

        Assert.Equal(1, await QueryPragmaLongAsync(conn, "foreign_keys", ct));
        Assert.Equal(5000, await QueryPragmaLongAsync(conn, "busy_timeout", ct));
        Assert.Equal(1, await QueryPragmaLongAsync(conn, "synchronous", ct));
        Assert.Equal(2, await QueryPragmaLongAsync(conn, "temp_store", ct));
    }

    [Fact]
    public async Task ShutdownAsync_WithCallback_HoldsLockDuringCallbackAndAllowsFileDeletion()
    {
        var ct = TestContext.Current.CancellationToken;
        var factory = CreateFactory();
        var lockService = new DatabaseLockService();

        await using (var ctx = await factory.CreateDbContextAsync(ct))
        {
            await ctx.Database.EnsureCreatedAsync(ct);
            await SqlitePragmas.ApplyStartupAsync(ctx, ct);
        }

        Assert.True(File.Exists(_dbPath));

        var enteredCallback = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowCallbackFinish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bool otherLockAcquiredBeforeCallbackFinished = false;
        bool callbackFinished = false;

        var shutdownTask = Task.Run(() => lockService.ShutdownAsync(factory, () =>
        {
            enteredCallback.SetResult();
            allowCallbackFinish.Task.GetAwaiter().GetResult();

            File.Delete(_dbPath);
            callbackFinished = true;
        }), ct);

        await enteredCallback.Task;

        // コールバック実行中に別タスクがロック獲得を試みてもブロックされること
        var competingTask = lockService.ExecuteLockedAsync(() =>
        {
            otherLockAcquiredBeforeCallbackFinished = !callbackFinished;
            return Task.CompletedTask;
        });

        await Task.Delay(50, ct);
        Assert.False(competingTask.IsCompleted);

        allowCallbackFinish.SetResult();

        await Task.WhenAll(shutdownTask, competingTask);

        Assert.False(otherLockAcquiredBeforeCallbackFinished);
        Assert.False(File.Exists(_dbPath));
    }

    [Fact]
    public async Task ShutdownAsync_WithCallback_PropagatesCallbackExceptionAndReleasesLock()
    {
        var ct = TestContext.Current.CancellationToken;
        var factory = CreateFactory();
        var lockService = new DatabaseLockService();

        await using (var ctx = await factory.CreateDbContextAsync(ct))
        {
            await ctx.Database.EnsureCreatedAsync(ct);
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            lockService.ShutdownAsync(factory, () => throw new InvalidOperationException("delete failed")));

        // 例外後もロックが確実に解放され、後続処理がデッドロックしないこと
        bool subsequentExecuted = false;
        await lockService.ExecuteLockedAsync(() =>
        {
            subsequentExecuted = true;
            return Task.CompletedTask;
        });

        Assert.True(subsequentExecuted);
    }
}
