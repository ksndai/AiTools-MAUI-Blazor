using Android.App;
using Android.Runtime;

namespace AiTools.Platforms.Android;

/// <summary>
/// Androidプラットフォームにおけるアプリケーションのライフサイクル管理と初期化
/// </summary>
[Application]
public class MainApplication : MauiApplication
{
    /// <summary>
    /// インスタンスの初期化およびプラットフォーム固有の例外ハンドラ登録
    /// </summary>
    public MainApplication(IntPtr handle, JniHandleOwnership ownership) : base(handle, ownership)
    {
        // Android .NET ランタイム環境における未処理例外の捕捉設定
        AndroidEnvironment.UnhandledExceptionRaiser += (sender, e) =>
        {
            GlobalCrashHandler.HandleException(e.Exception, "AndroidEnvironment");
        };

        // Java ネイティブレイヤーにおける未処理例外の捕捉設定
        Java.Lang.Thread.DefaultUncaughtExceptionHandler = new NativeCrashHandler(Java.Lang.Thread.DefaultUncaughtExceptionHandler);
    }

    /// <summary>
    /// MAUIアプリケーションインスタンスの生成
    /// </summary>
    protected override MauiApp CreateMauiApp()
    {
        return MauiProgram.CreateMauiApp();
    }

    /// <summary>
    /// Javaスレッドで発生したランタイム例外を受信するためのラッパークラス
    /// </summary>
    private class NativeCrashHandler(Java.Lang.Thread.IUncaughtExceptionHandler? original) : Java.Lang.Object, Java.Lang.Thread.IUncaughtExceptionHandler
    {
        /// <summary>
        /// 元のJava未捕捉例外ハンドラの参照（存在する場合）。これにより、独自処理後も元のハンドラが呼び出されるようにする。
        /// </summary>
        private readonly Java.Lang.Thread.IUncaughtExceptionHandler? _original = original;

        /// <summary>
        /// 未捕捉のJava例外の検知および共通例外ハンドラへの通知
        /// </summary>
        public void UncaughtException(Java.Lang.Thread thread, Java.Lang.Throwable throwable)
        {
            // Javaの例外情報およびスタックトレースに基づく例外オブジェクトの生成
            var ex = new Exception(throwable.Message + "\n" + throwable.StackTrace);

            // 共通ハンドラを用いたクラッシュログの記録
            GlobalCrashHandler.HandleException(ex, "JavaNative");

            // 元のハンドラが存在する場合は、引き続きそちらに例外を渡すことで、通常のクラッシュ処理も行われるようにする
            _original?.UncaughtException(thread, throwable);
        }
    }
}