namespace AiTools.Share.Utilities;

public static class GlobalCrashHandler
{
    public static void HandleException(Exception? ex, string source)
    {
        if (ex is null)
        {
            return;
        }

        try
        {
            AppLog.Fatal(ex, $"[{source}] アプリケーションが強制終了しました。");
            Log.CloseAndFlush();
        }
        catch
        {
            // クラッシュ処理中の二次例外で元の例外情報を失わないよう抑止
        }
    }
}