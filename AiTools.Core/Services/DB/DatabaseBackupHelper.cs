using Microsoft.Data.Sqlite;

namespace AiTools.Core.Services.DB;

/// <summary>
/// SQLite データベースのスナップショット作成およびバックアップ検証を行う補助クラス
/// </summary>
public static class DatabaseBackupHelper
{
    /// <summary>
    /// SQLite データベースファイルの先頭マジックヘッダー
    /// </summary>
    private static ReadOnlySpan<byte> SqliteHeader => "SQLite format 3\0"u8;

    /// <summary>
    /// VACUUM INTO を用いて WAL を含む整合性のある単一 SQLite スナップショットを作成する
    /// </summary>
    public static async Task CreateSnapshotAsync(
        AppDbContext dbContext,
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);

        if (File.Exists(destinationPath))
        {
            File.Delete(destinationPath);
        }

        var connection = dbContext.Database.GetDbConnection();
        bool shouldClose = connection.State != System.Data.ConnectionState.Open;
        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "VACUUM INTO $path;";
            var param = command.CreateParameter();
            param.ParameterName = "$path";
            param.Value = destinationPath;
            command.Parameters.Add(param);

            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync().ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// バックアップ SQLite ファイルの妥当性（ヘッダー・整合性・必須テーブル・マイグレーション世代）を検証する
    /// </summary>
    public static async Task ValidateBackupDatabaseAsync(
        string dbFilePath,
        IReadOnlySet<string> knownMigrations,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dbFilePath);

        if (!File.Exists(dbFilePath))
        {
            throw new InvalidOperationException("バックアップ内にデータベースファイルが見つかりません。");
        }

        // 先頭16バイトのSQLiteマジックヘッダー検証
        byte[] header = new byte[16];
        await using (var fs = File.OpenRead(dbFilePath))
        {
            if (await fs.ReadAtLeastAsync(header, 16, throwOnEndOfStream: false, cancellationToken).ConfigureAwait(false) < 16 ||
                !header.AsSpan().SequenceEqual(SqliteHeader))
            {
                throw new InvalidOperationException("有効なSQLiteデータベースファイルではありません。");
            }
        }

        // 読み取り専用で接続して整合性・テーブル・マイグレーション世代を検証
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = dbFilePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        };

        await using var connection = new SqliteConnection(builder.ToString());
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        // SQLite 整合性チェック
        await using (var checkCmd = connection.CreateCommand())
        {
            checkCmd.CommandText = "PRAGMA quick_check;";
            var result = (await checkCmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))?.ToString();
            if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("バックアップのデータベースファイルが破損しています。");
            }
        }

        // 必須テーブル（Histories）の存在確認
        await using (var tableCmd = connection.CreateCommand())
        {
            tableCmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'Histories';";
            var count = Convert.ToInt64(await tableCmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
            if (count == 0)
            {
                throw new InvalidOperationException("AiTools の履歴データベースではありません。");
            }
        }

        // 未知の新しいマイグレーションが含まれていないか検証
        await using (var migTableCmd = connection.CreateCommand())
        {
            migTableCmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '__EFMigrationsHistory';";
            var hasMigTable = Convert.ToInt64(await migTableCmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false)) > 0;
            if (hasMigTable)
            {
                await using var migCmd = connection.CreateCommand();
                migCmd.CommandText = "SELECT MigrationId FROM __EFMigrationsHistory;";
                await using var reader = await migCmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    var migrationId = reader.GetString(0);
                    if (!knownMigrations.Contains(migrationId))
                    {
                        throw new InvalidOperationException(
                            $"このバックアップはより新しいバージョンのアプリで作成されているため復元できません。({migrationId})");
                    }
                }
            }
        }
    }
}
