using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AiTools.Core.Services.DB;

/// <summary>
/// アプリケーション全体で使用する SQLite PRAGMA の一元定義
/// </summary>
public static class SqlitePragmas
{
    /// <summary>
    /// 接続オープンごとに適用する接続単位 PRAGMA 群
    /// </summary>
    public const string PerConnectionSql = """
        PRAGMA foreign_keys = ON;
        PRAGMA busy_timeout = 5000;
        PRAGMA synchronous = NORMAL;
        PRAGMA temp_store = MEMORY;
        PRAGMA mmap_size = 268435456;
        """;

    /// <summary>
    /// DB 終了時に WAL ファイルを本体へ反映して切り詰める PRAGMA
    /// </summary>
    public const string WalCheckpointTruncateSql = "PRAGMA wal_checkpoint(TRUNCATE);";

    /// <summary>
    /// DB 起動時に 1 回だけ適用する永続設定・メンテナンス用 PRAGMA 群
    /// </summary>
    private static readonly string[] StartupCommands =
    [
        "PRAGMA journal_mode = WAL;",        // 読み書きの並列実行を許可し、書き込みを高速化（DBヘッダに永続化）
        "PRAGMA auto_vacuum = INCREMENTAL;", // 不要データの削除後にファイルサイズを縮小する準備
        "PRAGMA incremental_vacuum(500);",   // 削除済みの空き領域をOSに返却（最大500ページ分）
        "PRAGMA optimize;"                   // クエリの実行計画を最適化し、検索速度を維持
    ];

    /// <summary>
    /// 起動時の永続設定・メンテナンス用 PRAGMA を順次適用する
    /// </summary>
    public static async Task ApplyStartupAsync(AppDbContext dbContext, CancellationToken cancellationToken = default)
    {
        foreach (var cmd in StartupCommands)
        {
            await dbContext.Database.ExecuteSqlRawAsync(cmd, cancellationToken).ConfigureAwait(false);
        }
    }
}

/// <summary>
/// SQLite 接続がオープンされるたびに、接続単位の PRAGMA を確実に適用する EF Core インターセプタ
/// </summary>
public sealed class SqlitePragmaConnectionInterceptor : DbConnectionInterceptor
{
    /// <summary>
    /// 共有インスタンス（AddDbContextFactory で毎回 new してサービスプロバイダキャッシュ肥大を防ぐため再利用する）
    /// </summary>
    public static readonly SqlitePragmaConnectionInterceptor Instance = new();

    /// <inheritdoc />
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var command = connection.CreateCommand();
        command.CommandText = SqlitePragmas.PerConnectionSql;
        command.ExecuteNonQuery();
    }

    /// <inheritdoc />
    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = SqlitePragmas.PerConnectionSql;
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
