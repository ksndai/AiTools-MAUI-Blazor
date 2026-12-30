using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AiTools.Tests.Services;

/// <summary>
/// テストごとに独立したインメモリSQLiteデータベースを提供するヘルパー
/// </summary>
internal sealed class TestSqliteDatabase : IDisposable
{
    private sealed class Factory(DbContextOptions<AppDbContext> options) : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
    }

    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AppDbContext> _options;

    public DbServiceDependencies Dependencies { get; }

    public TestSqliteDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var db = CreateContext();
        db.Database.EnsureCreated();

        Dependencies = new DbServiceDependencies(new Factory(_options), new DatabaseLockService());
    }

    public AppDbContext CreateContext() => new(_options);

    public void Dispose()
    {
        _connection.Dispose();
    }
}
