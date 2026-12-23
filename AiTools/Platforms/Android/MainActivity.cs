using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AndroidX.Activity;
using AndroidX.Core.View;

namespace AiTools.Platforms.Android;

/// <summary>
/// Androidプラットフォームにおけるメインアクティビティの実装
/// </summary>
[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true,
    LaunchMode = LaunchMode.SingleTask,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density,
    Exported = true)]
[IntentFilter(
    [Intent.ActionSend],
    Categories = [Intent.CategoryDefault],
    DataMimeType = "text/plain")]
public class MainActivity : MauiAppCompatActivity
{
    /// <summary>
    /// ディープリンクおよび共有データの状態管理サービス
    /// </summary>
    private IDeepLinkStateService? _deepLinkState;

    /// <summary>
    /// ログ出力用インスタンス
    /// </summary>
    private ILogger<MainActivity>? _logger;

    /// <summary>
    /// アクティビティ生成時の初期化処理
    /// </summary>
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // 画面表示領域の全画面化設定
        WindowCompat.SetDecorFitsSystemWindows(Window, false);

        // システムバーの高さに応じたレイアウト余白の自動調整設定
        var rootView = Window!.DecorView.FindViewById(global::Android.Resource.Id.Content);
        if (rootView is not null)
        {
            ViewCompat.SetOnApplyWindowInsetsListener(rootView, new WindowInsetsListener());
        }

        // 依存サービスの取得と起動ログの記録
        _deepLinkState = ServiceHelper.GetRequiredService<IDeepLinkStateService>();
        _logger = ServiceHelper.GetRequiredService<ILogger<MainActivity>>();
        var uiState = ServiceHelper.GetRequiredService<IUiStateService>();
        _logger.LogInformation("起動処理開始 (Android)");

        // OS用通知チャネルの構築
        NotificationChannelHelper.CreateAppChannels(this);

        // 共有インテントおよび通知タップ経由の遷移情報を処理
        _ = HandleIntentAsync(Intent);

        // システムの戻るボタン動作のカスタマイズ
        OnBackPressedDispatcher.AddCallback(this, new CustomOnBackPressedCallback(uiState));

        // アプリケーションライフサイクル管理サービスの開始
        var intent = new Intent(this, typeof(AndroidLifecycleService));
        StartService(intent);
    }

    /// <summary>
    /// アクティビティ実行中に新しいインテントを受信した際の処理
    /// </summary>
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);

        // 共有インテントおよび通知タップの再処理
        _ = HandleIntentAsync(intent);
    }

    /// <summary>
    /// インテントに応じた共有テキストおよび通知タップ処理の順次実行
    /// </summary>
    private async Task HandleIntentAsync(Intent? intent)
    {
        if (intent is null)
        {
            return;
        }

        // 共有インテントの受信確認とテキスト処理
        if (intent.Action == Intent.ActionSend && intent.Type == "text/plain")
        {
            await HandleSendTextAsync(intent);
        }

        // 通知タップ情報の解析
        await HandleNotificationTapAsync(intent);
    }

    /// <summary>
    /// 受信した共有テキストデータの解析と状態サービスへの通知
    /// </summary>
    private async Task HandleSendTextAsync(Intent intent)
    {
        try
        {
            // インテントからの共有テキスト抽出
            string? sharedText = intent.GetStringExtra(Intent.ExtraText);
            if (string.IsNullOrEmpty(sharedText) || _deepLinkState is null)
            {
                return;
            }

            await _deepLinkState.SetPendingSharedUrlAsync(sharedText);

            // 共有URL受信イベントの非同期通知
            await _deepLinkState.NotifySharedUrlReceivedAsync();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "共有テキストインテントの処理に失敗しました。");
        }
    }

    /// <summary>
    /// 通知タップ時に渡されたペイロード情報の処理
    /// </summary>
    private async Task HandleNotificationTapAsync(Intent intent)
    {
        try
        {
            if (_deepLinkState is null)
            {
                return;
            }

            // ペイロード情報の有無の確認
            if (intent.HasExtra(NotificationPayload.Payload))
            {
                var payload = intent.GetStringExtra(NotificationPayload.Payload);
                if (!string.IsNullOrEmpty(payload))
                {
                    // 遷移情報の保存とBlazor側への通知
                    await _deepLinkState.SetPendingNavigationPayloadAsync(payload);
                    await _deepLinkState.NotifyNavigationPayloadReceivedAsync();

                    // 重複実行防止のためのデータ破棄
                    intent.RemoveExtra(NotificationPayload.Payload);
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "通知タップの処理に失敗しました。");
        }
    }

    /// <summary>
    /// システムの戻るボタン押下をハンドリングするカスタムコールバック
    /// </summary>
    private class CustomOnBackPressedCallback(IUiStateService uiState) : OnBackPressedCallback(true)
    {
        /// <summary>
        /// 戻るボタン押下時のイベント通知処理
        /// </summary>
        public override void HandleOnBackPressed()
        {
            // UI状態サービスを介したボタン押下イベントの伝達
            uiState.NotifyBackButtonPressed();
        }
    }

    /// <summary>
    /// システムバー等のインセット情報に基づいたレイアウト調整の実施
    /// </summary>
    private class WindowInsetsListener : Java.Lang.Object, IOnApplyWindowInsetsListener
    {
        /// <summary>
        /// ウィンドウインセット適用時のパディング設定
        /// </summary>
        public WindowInsetsCompat OnApplyWindowInsets(global::Android.Views.View? v, WindowInsetsCompat? insets)
        {
            // オブジェクトの有効性確認
            if (v is null || insets is null)
            {
                return insets ?? WindowInsetsCompat.Consumed!;
            }

            // 監視対象とするシステム領域の定義
            var typeMask = WindowInsetsCompat.Type.SystemBars() | WindowInsetsCompat.Type.Ime();

            // 領域サイズに応じたビューパディングの適用
            var insetsMetrics = insets.GetInsets(typeMask);

            if (insetsMetrics is not null)
            {
                v.SetPadding(0, insetsMetrics.Top, 0, insetsMetrics.Bottom);
            }

            return insets;
        }
    }
}