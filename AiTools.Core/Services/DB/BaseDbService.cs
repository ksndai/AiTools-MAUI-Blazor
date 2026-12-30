namespace AiTools.Core.Services.DB;

/// <summary>
/// DB操作サービスの基底クラス。
/// 排他制御・コンテキスト管理・ログ出力を提供します。
/// </summary>
public abstract class BaseDbService(DbServiceDependencies dependencies)
{
    /// <summary>
    /// DBコンテキストファクトリー。排他ロック内でのDB操作に使用します。
    /// </summary>
    private IDbContextFactory<AppDbContext> ContextFactory => dependencies.ContextFactory;

    /// <summary>
    /// データベースロックサービス。DB操作の排他制御に使用します。
    /// </summary>
    private IDatabaseLockService DbLock => dependencies.DbLock;

    /// <summary>
    /// 排他ロック内でDB操作を実行します。
    /// </summary>
    protected async Task RunInLockAsync(
        Func<AppDbContext, Task> action,
        [CallerMemberName] string caller = "",
        [CallerFilePath] string filePath = "")
    {
        await DbLock.ExecuteLockedAsync(async () =>
        {
            await using var dbContext = await ContextFactory.CreateDbContextAsync();
            try
            {
                await action(dbContext);
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "DBエラー", caller: caller, filePath: filePath);
                throw;
            }
        });
    }

    /// <summary>
    /// 排他ロック内で値を返すDB操作を実行します。
    /// </summary>
    protected async Task<T> RunInLockAsync<T>(
        Func<AppDbContext, Task<T>> action,
        [CallerMemberName] string caller = "",
        [CallerFilePath] string filePath = "")
    {
        return await DbLock.ExecuteLockedAsync(async () =>
        {
            await using var dbContext = await ContextFactory.CreateDbContextAsync();
            try
            {
                var ret = await action(dbContext);
                return ret;
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "DBエラー", caller: caller, filePath: filePath);
                throw;
            }
        });
    }
}
