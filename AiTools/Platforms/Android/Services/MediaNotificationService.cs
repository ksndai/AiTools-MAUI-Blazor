using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics.Drawables;
using Android.Media;
using Android.Media.Session;
using Android.OS;
using AndroidSystemClock = Android.OS.SystemClock;

namespace AiTools.Platforms.Android.Services;

/// <summary>
/// メディア再生の通知およびセッションの管理サービス
/// </summary>
[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeMediaPlayback)]
public class MediaNotificationService : Service
{
    /// <summary>
    /// 再生アクションの識別子
    /// </summary>
    public const string ActionPlay = "com.aitools.action.PLAY";

    /// <summary>
    /// 一時停止アクションの識別子
    /// </summary>
    public const string ActionPause = "com.aitools.action.PAUSE";

    /// <summary>
    /// 停止アクションの識別子
    /// </summary>
    public const string ActionStop = "com.aitools.action.STOP";

    /// <summary>
    /// 前のコンテンツへの移動アクションの識別子
    /// </summary>
    public const string ActionPrevious = "com.aitools.action.PREVIOUS";

    /// <summary>
    /// ログ出力用インスタンス
    /// </summary>
    private ILogger<MediaNotificationService>? _logger;

    /// <summary>
    /// 音声再生制御用サービス
    /// </summary>
    private IAudioPlaybackService? _audioPlaybackService;

    /// <summary>
    /// 再生中の音声コンテンツの管理インスタンス
    /// </summary>
    private IActiveAudioTracker? _activeAudioTracker;

    /// <summary>
    /// メディアセッションの管理インスタンス
    /// </summary>
    private MediaSession? _mediaSession;

    /// <summary>
    /// 通知識別子の取得
    /// </summary>
    private static int NotificationId => NotificationIds.AndroidMediaPlaybackId;

    /// <summary>
    /// サービスの初期化処理
    /// </summary>
    public override void OnCreate()
    {
        base.OnCreate();

        // 依存サービスの取得
        _logger = ServiceHelper.GetService<ILogger<MediaNotificationService>>();
        _audioPlaybackService = ServiceHelper.GetService<IAudioPlaybackService>();
        _activeAudioTracker = ServiceHelper.GetService<IActiveAudioTracker>();

        _logger?.LogDebug("MediaNotificationService を初期化します。");

        try
        {
            // メディアセッションの初期設定
            _mediaSession = new MediaSession(ApplicationContext!, "AiToolsMediaSession")
            {
                Active = true
            };

            // 操作コールバックの登録
            if (_audioPlaybackService is not null)
            {
                _mediaSession.SetCallback(new MediaSessionCallback(_audioPlaybackService));
            }

            // フォアグラウンドサービスとしての開始設定
            var channelId = NotificationId.ToString();
            var notification = ForegroundServiceHelper.CreateDummyNotification(this, channelId);
            StartForeground(NotificationId, notification, ForegroundService.TypeMediaPlayback);

            // 再生イベントの購読
            _audioPlaybackService?.OnStateChanged += OnPlaybackStateChanged;

            // 通知表示の更新
            UpdateNotification();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "MediaNotificationService の初期化処理中にエラーが発生しました。");
            StopSelf();
        }
    }

    /// <summary>
    /// コマンド要求の受信処理
    /// </summary>
    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        // 要求されたアクションの判定と実行
        if (intent is not null && !string.IsNullOrEmpty(intent.Action))
        {
            _ = HandleActionAsync(intent.Action);
        }

        // 通知表示の更新
        UpdateNotification();
        return StartCommandResult.Sticky;
    }

    /// <summary>
    /// アクションに応じた非同期処理の実行
    /// </summary>
    private async Task HandleActionAsync(string action)
    {
        // 再生サービス未割り当て時の処理終了
        if (_audioPlaybackService is null)
        {
            return;
        }

        try
        {
            // 各種アクションに応じた再生制御
            switch (action)
            {
                case ActionPlay:
                    await _audioPlaybackService.ResumeAsync();
                    break;
                case ActionPause:
                    await _audioPlaybackService.PauseAsync();
                    break;
                case ActionPrevious:
                    await _audioPlaybackService.PreviousAsync();
                    break;
                case ActionStop:
                    await _audioPlaybackService.StopAsync();
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "アクション実行エラー。Action: {Action}", action);
        }
    }

    /// <summary>
    /// 通知の表示更新処理
    /// </summary>
    private void UpdateNotification()
    {
        // メディアセッション未生成時の処理終了
        if (_mediaSession is null)
        {
            {
                return;
            }
        }

        // 通知表示用データの生成
        var appContext = ApplicationContext!;
        var channelId = NotificationId.ToString();
        var title = _activeAudioTracker?.CurrentRequest?.Title ?? "再生中の音声はありません";
        var isPlaying = _audioPlaybackService?.CurrentState == PlayerState.Playing;

        var pendingIntentFlags = PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable;

        // アプリ起動用インテントの生成
        var openAppIntent = new Intent(appContext, typeof(MainActivity));
        openAppIntent.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);
        var openAppPendingIntent = PendingIntent.GetActivity(appContext, 0, openAppIntent, pendingIntentFlags);

        // 各種操作用インテントの生成
        var prevIntent = new Intent(appContext, typeof(MediaNotificationService)).SetAction(ActionPrevious);
        var prevPendingIntent = PendingIntent.GetService(appContext, 1, prevIntent, pendingIntentFlags);

        var playPauseActionType = isPlaying ? ActionPause : ActionPlay;
        var playPauseIntent = new Intent(appContext, typeof(MediaNotificationService)).SetAction(playPauseActionType);
        var playPausePendingIntent = PendingIntent.GetService(appContext, 2, playPauseIntent, pendingIntentFlags);

        var stopIntent = new Intent(appContext, typeof(MediaNotificationService)).SetAction(ActionStop);
        var stopPendingIntent = PendingIntent.GetService(appContext, 3, stopIntent, pendingIntentFlags);

        // 通知ボタン用アクションの構築
        var prevIcon = Icon.CreateWithResource(appContext, Resource.Drawable.app_skip_previous);
        var prevAction = new Notification.Action.Builder(prevIcon, "先頭にスキップ", prevPendingIntent).Build();

        var playPauseIconRes = isPlaying ? Resource.Drawable.app_pause : Resource.Drawable.app_play_arrow;
        var playPauseIcon = Icon.CreateWithResource(appContext, playPauseIconRes);
        var playPauseAction = new Notification.Action.Builder(playPauseIcon, isPlaying ? "一時停止" : "再生", playPausePendingIntent).Build();

        var stopIcon = Icon.CreateWithResource(appContext, Resource.Drawable.app_stop);
        var stopAction = new Notification.Action.Builder(stopIcon, "停止", stopPendingIntent).Build();

        // メディアメタデータの設定
        var durationMs = (long)((_audioPlaybackService?.Duration ?? 0) * 1000);
        var metadata = new MediaMetadata.Builder()
            .PutString(MediaMetadata.MetadataKeyTitle, title)!
            .PutString(MediaMetadata.MetadataKeyArtist, DefaultAudio.Artist)!
            .PutLong(MediaMetadata.MetadataKeyDuration, durationMs)!
            .Build();
        _mediaSession.SetMetadata(metadata);

        // 再生状態および表示制御情報の適用
        var positionMs = (long)((_audioPlaybackService?.CurrentPosition ?? 0) * 1000);
        var speed = isPlaying ? (float)(_audioPlaybackService?.CurrentPlaybackRate ?? 1.0) : 0f;

        var stateBuilder = new PlaybackState.Builder()
            .SetActions(PlaybackState.ActionPlay |
                        PlaybackState.ActionPause |
                        PlaybackState.ActionStop |
                        PlaybackState.ActionSkipToPrevious |
                        PlaybackState.ActionSeekTo);

        stateBuilder!.SetState(
            isPlaying ? PlaybackStateCode.Playing : PlaybackStateCode.Paused,
            positionMs,
            speed,
            AndroidSystemClock.ElapsedRealtime());

        _mediaSession.SetPlaybackState(stateBuilder.Build());

        // 通知オブジェクトの構築
        var builder = new Notification.Builder(appContext, channelId)
            .SetContentTitle(title)
            .SetContentText(DefaultAudio.Artist)
            .SetSmallIcon(Resource.Drawable.app_music_note)
            .SetContentIntent(openAppPendingIntent)
            .SetOngoing(isPlaying)
            .SetVisibility(NotificationVisibility.Public);

        builder.AddAction(prevAction);
        builder.AddAction(playPauseAction);
        builder.AddAction(stopAction);

        var mediaStyle = new Notification.MediaStyle()
            .SetMediaSession(_mediaSession.SessionToken)!
            .SetShowActionsInCompactView(0, 1, 2);

        builder.SetStyle(mediaStyle);

        var notification = builder.Build();

        // 通知のフォアグラウンド反映
        if (notification is not null)
        {
            StartForeground(NotificationId, notification, ForegroundService.TypeMediaPlayback);
        }
    }

    /// <summary>
    /// 再生状態変更時のイベント処理
    /// </summary>
    private Task OnPlaybackStateChanged()
    {
        // 通知表示の更新
        UpdateNotification();
        return Task.CompletedTask;
    }

    /// <summary>
    /// サービスバインド時の処理
    /// </summary>
    public override IBinder? OnBind(Intent? intent) => null;

    /// <summary>
    /// サービスの破棄処理
    /// </summary>
    public override void OnDestroy()
    {
        _logger?.LogDebug("MediaNotificationService を破棄します。");

        // イベント購読の解除
        _audioPlaybackService?.OnStateChanged -= OnPlaybackStateChanged;

        // メディアセッションのリソース解放
        if (_mediaSession is not null)
        {
            _mediaSession.Active = false;
            _mediaSession.Release();
            _mediaSession.Dispose();
            _mediaSession = null;
        }

        base.OnDestroy();
    }

    /// <summary>
    /// メディアセッションからの操作要求を受け付けるコールバック
    /// </summary>
    private class MediaSessionCallback(IAudioPlaybackService audioPlaybackService) : MediaSession.Callback
    {
        /// <summary>
        /// 音声再生制御サービス
        /// </summary>
        private readonly IAudioPlaybackService _audioPlaybackService = audioPlaybackService;

        /// <summary>
        /// 再生要求受信時の処理
        /// </summary>
        public override async void OnPlay()
        {
            // 再生の再開
            await _audioPlaybackService.ResumeAsync();
        }

        /// <summary>
        /// 一時停止要求受信時の処理
        /// </summary>
        public override async void OnPause()
        {
            // 再生の一時停止
            await _audioPlaybackService.PauseAsync();
        }

        /// <summary>
        /// 前のコンテンツへの移動要求受信時の処理
        /// </summary>
        public override async void OnSkipToPrevious()
        {
            // 前のコンテンツへの移動
            await _audioPlaybackService.PreviousAsync();
        }

        /// <summary>
        /// 停止要求受信時の処理
        /// </summary>
        public override async void OnStop()
        {
            // 再生の停止
            await _audioPlaybackService.StopAsync();
        }

        /// <summary>
        /// 指定位置へのシーク要求受信時の処理
        /// </summary>
        public override async void OnSeekTo(long pos)
        {
            // 指定位置へのシーク実行
            await _audioPlaybackService.SeekAsync(pos / 1000.0);
        }
    }
}