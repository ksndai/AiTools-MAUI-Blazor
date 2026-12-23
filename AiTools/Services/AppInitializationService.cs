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
    Exception? InitializationException { get; set; }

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
public class AppInitializationService(AppInitializationDependencies deps) : IAppInitializationService
{
    /// <summary>
    /// 初期化処理の実行状態フラグ
    /// </summary>
    public bool IsInitializing { get; private set; } = true;

    /// <summary>
    /// 初期化失敗時のエラー
    /// </summary>
    public Exception? InitializationException { get; set; }

    /// <summary>
    /// データベース最適化コマンド群
    /// </summary>
    private static readonly string[] PragmaCommands =
    [
        "PRAGMA journal_mode = WAL;",       // 読み書きの並列実行を許可し、書き込みを高速化
        "PRAGMA synchronous = NORMAL;",     // 書き込み完了を待つタイミングを調整（速度と安全性の両立）
        "PRAGMA busy_timeout = 5000;",      // 他の処理が使用中の際、エラーを出すまで5秒間待機する
        "PRAGMA temp_store = MEMORY;",      // 一時テーブルやインデックスをメモリ上で処理して高速化
        "PRAGMA foreign_keys = ON;",        // リレーションシップ（親子関係の削除など）を有効化
        "PRAGMA mmap_size = 268435456;",    // 最大256MB分をメモリにマップしてファイルアクセスを高速化
        "PRAGMA auto_vacuum = INCREMENTAL;",// 不要データの削除後にファイルサイズを縮小する準備
        "PRAGMA incremental_vacuum(500);",  // 削除済みの空き領域をOSに返却（最大500ページ分）
        "PRAGMA optimize;"                  // クエリの実行計画を最適化し、検索速度を維持
    ];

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
            await OnStateChanged.InvokeEventSafelyAsync();

            // 過去の異常終了ログの確認
            CheckPreviousCrash();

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

            // 設定の妥当性検証
            var validationResult = deps.SettingsService.Validate();
            InitializationException = validationResult is null ? null : new Exception(validationResult);

            // オーディオ再生機能の準備
            await InitializeAudioPlayback();
        }
        catch (Exception ex)
        {
            // 例外発生時のエラー状態記録
            InitializationException = new Exception("初期化中に予期せぬエラーが発生しました。", ex);
            deps.Logger.LogError(ex, "アプリケーションの初期化中にエラーが発生しました。");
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
        await deps.AudioPlaybackService.InitializePlayerAsync();
    }

    /// <summary>
    ///オーディオファイルのクリーンアップ
    /// </summary>
    private async Task CleanupAudioFiles()
    {
        // 一時オーディオディレクトリのクリーンアップ
        deps.AudioFileManager.CleanupTemporaryAudioDirectories();

        // データベースとファイルシステムの不整合を解消するクリーンアップ処理
        await deps.AudioFileManager.CleanupOrphanedAudioAsync();
    }

    /// <summary>
    /// データベースの移行と最適化設定の適用
    /// </summary>
    private async Task InitializeDatabaseAsync()
    {
        await deps.DatabaseLockService.ExecuteLockedAsync(async () =>
        {
            // スキーマの更新処理
            using var dbContext = await deps.DbFactory.CreateDbContextAsync();
            await dbContext.Database.MigrateAsync();

            // パフォーマンス最適化設定の適用
            foreach (var cmd in PragmaCommands)
            {
                await dbContext.Database.ExecuteSqlRawAsync(cmd);
            }
        });
    }

    /// <summary>
    /// 設定情報の読み込みとモデルサービスの並列初期化
    /// </summary>
    private async Task InitializeSettingsAndModelsAsync()
    {
        // 基盤となる設定情報のロード
        await deps.SettingsService.InitializeAsync();
        await deps.SettingsService.LoadSecretsAsync();

        // 依存する各サービスの解決
        var geminiModelService = deps.GeminiModelService.Value;
        var openRouterModelService = deps.OpenRouterModelService.Value;
        var googleCloudTtsVoiceService = deps.GoogleCloudTtsVoiceService.Value;

        // 全サービスの初期化を並列実行
        await Task.WhenAll(
            geminiModelService.InitializeAsync(),
            openRouterModelService.InitializeAsync(),
            googleCloudTtsVoiceService.InitializeAsync()
        );
    }

    /// <summary>
    /// 未処理クラッシュログの検知と出力
    /// </summary>
    public static void CheckPreviousCrash()
    {
        // ログファイルのパス特定
        string crashPath = Path.Combine(FileSystem.CacheDirectory, LogConstants.CrashLogName);

        // ログ存在時の記録処理
        if (File.Exists(crashPath))
        {
            // ログ内容の読み込み
            var content = File.ReadAllText(crashPath);

            // 外部ログへの出力
            Log.Error("--- PREVIOUS CRASH DETECTED ---\n{Content}", content);

            // 処理済みファイルの削除
            FileHelper.DeleteFileSafe(crashPath);
        }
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
                    // 保持期限の超過判定
                    bool isOldFile = (now - file.LastWriteTime) > expiration;

                    if (isOldFile)
                    {
                        // 該当ファイルの削除
                        FileHelper.DeleteFileSafe(file.FullName);
                        deletedCount++;
                    }
                }
            }

            // 削除結果のサマリー記録
            if (deletedCount > 0)
            {
                deps.Logger.LogDebug("一時ファイルのクリーンアップ完了: {Count}個のファイルを削除しました。", deletedCount);
            }
        }
        catch (Exception ex)
        {
            // クリーンアップ処理全体の失敗記録
            deps.Logger.LogWarning(ex, "一時ファイルのクリーンアップ中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// 保持期間を超過した古い履歴と関連データの自動削除
    /// </summary>
    private async Task CleanupExpiredHistoriesAsync()
    {
        try
        {
            var retentionPeriod = deps.SettingsService.GetCurrentSettings().History.RetentionPeriod;
            if (retentionPeriod == HistoryRetentionPeriod.None)
            {
                return;
            }

            var threshold = DateTime.Now.AddDays(-(int)retentionPeriod);
            var deletedCount = await deps.HistoryManager.Value.DeleteExpiredHistoriesAsync(threshold);

            if (deletedCount > 0)
            {
                deps.Logger.LogInformation("保持期限切れの履歴を自動削除しました: {Count}件 (設定: {Period})", deletedCount, retentionPeriod);
            }
        }
        catch (Exception ex)
        {
            deps.Logger.LogWarning(ex, "保持期限切れ履歴の自動削除中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// データベースの物理削除および再作成処理
    /// </summary>
    public async Task RecreateDatabaseAsync()
    {
        deps.Logger.LogInformation("データベースの物理初期化および再作成プロセスを開始します。");

        // ファイルロック解除のためのデータベース接続終了処理
        await deps.DatabaseLockService.ShutdownAsync(deps.DbFactory);

        // データベース関連ファイルの物理削除処理
        foreach (var path in DatabaseConstants.GetRelatedFilePaths(FileSystem.AppDataDirectory))
        {
            File.Delete(path);
        }

        // 初期化処理
        await InitializeAsync();

        deps.Logger.LogInformation("データベースの再作成が正常に終了しました。");
    }
}