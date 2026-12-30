namespace AiTools.Services;

/// <summary>
/// アプリケーションの初期化状態の管理および制御用インターフェース
/// </summary>
public interface IAppInitializationService
{
    /// <summary>
    /// 初期化処理の実行状態フラグ
    /// </summary>
    bool IsInitializing { get; }

    /// <summary>
    /// 初期化処理の完了状態
    /// </summary>
    bool IsInitialized => !IsInitializing && InitializationException is null;

    /// <summary>
    /// 初期化失敗時のエラー
    /// </summary>
    Exception? InitializationException { get; }

    /// <summary>
    /// 状態変更通知イベント
    /// </summary>
    event Func<Task>? OnStateChanged;

    /// <summary>
    /// コンポーネント群の一括初期化処理
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// データベースの物理削除および再作成処理
    /// </summary>
    Task RecreateDatabaseAsync();
}

/// <summary>
/// 各種コンポーネントの初期化管理の実装
/// </summary>
public class AppInitializationService(
    ISettingsService settingsService,
    IDbContextFactory<AppDbContext> dbFactory,
    IDatabaseLockService databaseLockService,
    IAudioPlaybackService audioPlaybackService,
    IAudioFileManager audioFileManager,
    IGeminiModelService geminiModelService,
    IOpenRouterModelService openRouterModelService,
    IGoogleCloudTtsVoiceService googleCloudTtsVoiceService,
    IHistoryManager historyManager) : IAppInitializationService
{
    /// <summary>
    /// 初期化処理の実行状態フラグ
    /// </summary>
    public bool IsInitializing { get; private set; } = true;

    /// <summary>
    /// 初期化失敗時のエラー
    /// </summary>
    public Exception? InitializationException { get; private set; }

    /// <summary>
    /// 状態変更通知イベント
    /// </summary>
    public event Func<Task>? OnStateChanged;

    /// <summary>
    /// アプリケーション起動時のセットアップ処理
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            // 初期化開始の状態更新
            IsInitializing = true;
            InitializationException = null;
            await OnStateChanged.InvokeEventSafelyAsync();

            // データベースのセットアップ
            await InitializeDatabaseAsync();

            // 設定および外部モデルサービスの初期化
            await InitializeSettingsAndModelsAsync();

            // 保持期限切れ履歴のクリーンアップ
            await CleanupExpiredHistoriesAsync();

            // オーディオファイルのクリーンアップ
            await CleanupAudioFiles();

            // 不要な一時ファイルの削除
            CleanupTemporaryFiles();

            // オーディオ再生機能の準備
            await InitializeAudioPlayback();

            AppLog.Information("アプリケーションの初期化が完了しました。");
        }
        catch (Exception ex)
        {
            // 例外発生時のエラー状態記録
            InitializationException = new Exception("初期化中に予期せぬエラーが発生しました。", ex);
            AppLog.Error(ex, "アプリケーションの初期化中にエラーが発生しました。");
        }
        finally
        {
            // 処理完了後の状態更新と通知
            IsInitializing = false;
            await OnStateChanged.InvokeEventSafelyAsync();
        }
    }

    /// <summary>
    /// 音声再生機能の非同期初期化
    /// </summary>
    private async Task InitializeAudioPlayback()
    {
        await audioPlaybackService.InitializePlayerAsync();
    }

    /// <summary>
    ///オーディオファイルのクリーンアップ
    /// </summary>
    private async Task CleanupAudioFiles()
    {
        // 一時オーディオディレクトリのクリーンアップ
        audioFileManager.CleanupTemporaryAudioDirectories();

        // データベースとファイルシステムの不整合を解消するクリーンアップ処理
        await audioFileManager.CleanupOrphanedAudioAsync();
    }

    /// <summary>
    /// データベースの移行と最適化設定の適用
    /// </summary>
    private async Task InitializeDatabaseAsync()
    {
        await databaseLockService.ExecuteLockedAsync(async () =>
        {
            // スキーマの更新処理
            using var dbContext = await dbFactory.CreateDbContextAsync();
            await dbContext.Database.MigrateAsync();

            // 起動時の永続設定およびメンテナンス用PRAGMAの適用
            await SqlitePragmas.ApplyStartupAsync(dbContext);
        });
    }

    /// <summary>
    /// 設定情報の読み込みとモデルサービスの並列初期化
    /// </summary>
    private async Task InitializeSettingsAndModelsAsync()
    {
        // 基盤となる設定情報のロード
        await settingsService.InitializeAsync();
        await settingsService.LoadSecretsAsync();

        // 全サービスの初期化を並列実行
        await Task.WhenAll(
            geminiModelService.InitializeAsync(),
            openRouterModelService.InitializeAsync(),
            googleCloudTtsVoiceService.InitializeAsync()
        );
    }

    /// <summary>
    /// 一時ディレクトリのクリーンアップ
    /// </summary>
    private void CleanupTemporaryFiles()
    {
        try
        {
            // 削除基準の設定
            var now = DateTime.Now;
            var expiration = TimeSpan.FromDays(1); // 1日以上経過したファイルを削除対象とする
            int deletedCount = 0;

            // 対象パスのリスト
            string[] targets = [FileSystem.CacheDirectory];

            foreach (var dir in targets)
            {
                // ディレクトリの有無を確認
                if (!Directory.Exists(dir))
                {
                    continue;
                }

                // ファイル情報の走査
                var directoryInfo = new DirectoryInfo(dir);

                // サブディレクトリも含めた列挙オプションの設定
                var enumerationOptions = new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    IgnoreInaccessible = true
                };

                // ファイルごとの削除判定と実行
                foreach (var file in directoryInfo.EnumerateFiles("*", enumerationOptions))
                {
                    if ((now - file.LastWriteTime) > expiration)
                    {
                        FileHelper.DeleteFileSafe(file.FullName);
                        deletedCount++;
                    }
                }
            }

            // 削除結果のサマリー記録
            if (deletedCount > 0)
            {
                AppLog.Debug($"一時ファイルのクリーンアップ完了: {deletedCount}個のファイルを削除しました。");
            }
        }
        catch (Exception ex)
        {
            // クリーンアップ処理全体の失敗記録
            AppLog.Warning(ex, "一時ファイルのクリーンアップ中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// 保持期間を超過した古い履歴と関連データの自動削除
    /// </summary>
    private async Task CleanupExpiredHistoriesAsync()
    {
        try
        {
            var retentionPeriod = settingsService.GetCurrentSettings().History.RetentionPeriod;
            if (retentionPeriod == HistoryRetentionPeriod.None)
            {
                return;
            }

            var threshold = DateTime.Now.AddDays(-(int)retentionPeriod);
            var deletedCount = await historyManager.DeleteExpiredHistoriesAsync(threshold);

            if (deletedCount > 0)
            {
                AppLog.Information($"保持期限切れの履歴を自動削除しました: {deletedCount}件 (設定: {retentionPeriod})");
            }
        }
        catch (Exception ex)
        {
            AppLog.Warning(ex, "保持期限切れ履歴の自動削除中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// データベースの物理削除および再作成処理
    /// </summary>
    public async Task RecreateDatabaseAsync()
    {
        AppLog.Information("データベースの物理初期化および再作成プロセスを開始します。");

        // 排他ロックを保持したまま接続解放と物理ファイル削除を原子的に実行
        await databaseLockService.ShutdownAsync(dbFactory, () =>
        {
            foreach (var path in DatabaseConstants.GetRelatedFilePaths(FileSystem.AppDataDirectory))
            {
                File.Delete(path);
            }
        });

        // 初期化処理
        await InitializeAsync();

        AppLog.Information("データベースの再作成が正常に終了しました。");
    }
}