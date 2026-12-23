namespace AiTools.Core.Services.DB;

/// <summary>
/// データベース関連サービスの共通依存関係を保持するコンテナクラス
/// </summary>
public class DbServiceDependencies(
    IDbContextFactory<AppDbContext> contextFactory,
    IDatabaseLockService dbLock,
    ILoggerFactory loggerFactory)
{
    public IDbContextFactory<AppDbContext> ContextFactory { get; } = contextFactory;
    public IDatabaseLockService DbLock { get; } = dbLock;
    public ILoggerFactory LoggerFactory { get; } = loggerFactory;
}
