namespace AiTools.Share.Utilities;

/// <summary>
/// アプリケーションの異常終了時における例外情報の記録管理
/// </summary>
public static class GlobalCrashHandler
{
    /// <summary>
    /// 発生した例外情報のログ出力およびファイル保存
    /// </summary>
    public static void HandleException(Exception? ex, string source)
    {
        // 対象例外の有効性判定
        if (ex is null)
        {
            return;
        }

        try
        {
            // 永続化先情報の特定
            string crashLogPath = Path.Combine(FileSystem.CacheDirectory, LogConstants.CrashLogName);

            // 出力用テキストの構成
            var message = $"""
                --- CRASH LOG ---
                DateTime: {DateTime.Now.ToLogString()}
                Source: {source}
                Details:
                {ex}
                """;

            // 外部ファイルへの即時保存
            File.WriteAllText(crashLogPath, message);

            // ロギングフレームワークへの詳細出力
            Log.Fatal(ex, "[{Source}] アプリケーションが強制終了しました。", source);
            Log.CloseAndFlush();
        }
        catch
        {
            // 記録処理自体の例外抑制
        }
    }
}