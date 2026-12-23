namespace AiTools.Core.Services.DB;

/// <summary>
/// データベース操作における排他制御のインターフェース
/// </summary>
public interface IDatabaseLockService
{
    /// <summary>
    /// 非同期処理の排他実行
    /// </summary>
    Task ExecuteLockedAsync(Func<Task> action);

    /// <summary>
    /// 戻り値を伴う非同期処理の排他実行
    /// </summary>
    Task<T> ExecuteLockedAsync<T>(Func<Task<T>> action);

    /// <summary>
    /// データベースの終了処理の実行
    /// </summary>
    Task ShutdownAsync(IDbContextFactory<AppDbContext> contextFactory);
}

/// <summary>
/// データベース操作における排他制御の提供
/// </summary>
public class DatabaseLockService(ILogger<DatabaseLockService> logger) : IDatabaseLockService
{
    /// <summary>
    /// 排他制御用セマフォの保持
    /// </summary>
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    /// <summary>
    /// 戻り値のない非同期処理の排他実行
    /// </summary>
    public async Task ExecuteLockedAsync(Func<Task> action)
    {
        await _semaphore.WaitAsync();

        try
        {
            await action();
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// 戻り値を伴う非同期処理の排他実行
    /// </summary>
    public async Task<T> ExecuteLockedAsync<T>(Func<Task<T>> action)
    {
        await _semaphore.WaitAsync();

        try
        {
            return await action();
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// データベースの終了処理およびリソースの解放
    /// </summary>
    public async Task ShutdownAsync(IDbContextFactory<AppDbContext> contextFactory)
    {
        await ExecuteLockedAsync(async () =>
        {
            try
            {
                SqliteConnection.ClearAllPools();

                using var dbContext = await contextFactory.CreateDbContextAsync();
                var connection = dbContext.Database.GetDbConnection();

                await connection.OpenAsync();

                try
                {
                    await dbContext.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(TRUNCATE);");
                }
                finally
                {
                    await connection.CloseAsync();
                }

                SqliteConnection.ClearAllPools();
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "DBシャットダウン処理中にエラーが発生しました。");
            }
        });
    }
}
