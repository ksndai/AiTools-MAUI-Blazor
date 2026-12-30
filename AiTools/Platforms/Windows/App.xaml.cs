using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.Windows.AppLifecycle;

namespace AiTools.Platforms.Windows;

/// <summary>
/// Windowsプラットフォームにおけるアプリケーションの初期化とインスタンス管理
/// </summary>
public partial class App : MauiWinUIApplication
{
    /// <summary>
    /// コンストラクタによる初期化およびWindows UI固有の例外ハンドリング設定
    /// </summary>
    public App()
    {
        InitializeComponent();

        // WinUIレイヤーでの未処理例外の捕捉と共通ハンドラへの委譲
        UnhandledException += (sender, e) =>
        {
            GlobalCrashHandler.HandleException(e.Exception, "WinUI");
            e.Handled = false;
        };
    }

    /// <summary>
    /// MAUIアプリケーションインスタンスの生成
    /// </summary>
    protected override MauiApp CreateMauiApp()
    {
        return MauiProgram.CreateMauiApp();
    }

    /// <summary>
    /// アプリケーション起動時におけるインスタンス制御とイベント登録
    /// </summary>
    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        // アプリケーション識別子の定義
        const string AppKey = "F4E4DF7C-863F-40E1-AF66-E4A2AF9A1C08";

        // インスタンスの重複チェックとアクティベーション情報の取得
        var mainInstance = AppInstance.FindOrRegisterForKey(AppKey);
        var activatedArgs = AppInstance.GetCurrent().GetActivatedEventArgs();

        // 多重起動時におけるメインインスタンスへのリダイレクトとプロセスの終了（STAスレッドでのデッドロック回避のため別スレッドで待機）
        if (!mainInstance.IsCurrent)
        {
            Task.Run(() => mainInstance.RedirectActivationToAsync(activatedArgs).AsTask()).GetAwaiter().GetResult();
            Process.GetCurrentProcess().Kill();
            return;
        }

        // メインインスタンスでのアクティブ化および通知イベントの購読
        mainInstance.Activated += App_Activated;
        LocalNotificationService.NotificationClicked += OnNotificationClicked;

        base.OnLaunched(args);

        // 起動情報の記録
        AppLog.Information("起動処理開始 (Windows)");
    }

    /// <summary>
    /// アプリケーションのアクティブ化要求に対するウィンドウ表示の制御
    /// </summary>
    private void App_Activated(object? sender, AppActivationArguments e)
    {
        ActivateWindow();
    }

    /// <summary>
    /// 通知クリックをトリガーとしたウィンドウの前面表示
    /// </summary>
    private Task OnNotificationClicked()
    {
        try
        {
            ActivateWindow();
        }
        catch (Exception ex)
        {
            // 処理失敗時の例外記録
            AppLog.Error(ex, "通知クリック時のウィンドウ前面表示に失敗しました。");
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// ウィンドウを最前面に配置するためのプラットフォーム固有の操作
    /// </summary>
    private static void ActivateWindow()
    {
        // 現在のウィンドウインスタンスとプラットフォームビューの取得
        var window = Microsoft.Maui.Controls.Application.Current?.Windows[0];
        if (window is null)
        {
            return;
        }

        if (window.Handler?.PlatformView is not MauiWinUIWindow nativeWindow)
        {
            return;
        }

        // ディスパッチャを経由したZオーダおよび表示状態の制御
        nativeWindow.DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Normal, () =>
        {
            var appWindow = nativeWindow.AppWindow;

            if (appWindow.Presenter is OverlappedPresenter p)
            {
                p.Restore();
            }

            appWindow.MoveInZOrderAtTop();
        });
    }
}