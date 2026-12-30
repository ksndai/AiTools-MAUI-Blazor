using Android.App;
using Android.Content;
using Android.Content.PM;
using AndroidX.Media3.Common;
using AndroidX.Media3.ExoPlayer;
using AndroidX.Media3.Session;
using AndroidLooper = Android.OS.Looper;
using PlayerConsts = AndroidX.Media3.Common.BasePlayer.InterfaceConsts;

namespace AiTools.Platforms.Android.Services;

/// <summary>
/// AndroidX Media3 の MediaSessionService を用いた音声再生・メディア通知管理サービス
/// </summary>
[Service(Exported = true, ForegroundServiceType = ForegroundService.TypeMediaPlayback)]
[IntentFilter([ServiceInterface])]
public class MediaNotificationService : MediaSessionService
{
    /// <summary>
    /// 単一トラック再生のためコントローラ・通知へ公開しないコマンド群
    /// </summary>
    private static readonly int[] DisabledCommands =
    [
        PlayerConsts.CommandSeekToNext,
        PlayerConsts.CommandSeekToNextMediaItem,
        PlayerConsts.CommandSeekToPreviousMediaItem,
    ];

    /// <summary>
    /// Media3 メディアセッション
    /// </summary>
    private MediaSession? _mediaSession;

    /// <summary>
    /// サービスの初期化処理
    /// </summary>
    public override void OnCreate()
    {
        base.OnCreate();

        AppLog.Debug("MediaNotificationService (Media3) を初期化します。");

        try
        {
            // Idle 遷移時（停止＋アイテムクリア時）に通知を残さない設定
            SetShowNotificationForIdlePlayer(ShowNotificationForIdlePlayerNever);

            // 既存の通知チャネル・通知ID・アイコンを Media3 通知プロバイダへ設定
            var notificationProvider = new DefaultMediaNotificationProvider.Builder(this)
                .SetChannelId(NotificationIds.AndroidMediaPlaybackId.ToString())!
                .SetNotificationId(NotificationIds.AndroidMediaPlaybackId)!
                .Build()!;
            notificationProvider.SetSmallIcon(Resource.Drawable.app_music_note);
            SetMediaNotificationProvider(notificationProvider);

            // ExoPlayer の構築
            var exoPlayer = new ExoPlayerBuilder(this)
                .SetLooper(AndroidLooper.MainLooper!)!
                .Build()!;

            var audioAttributes = new AudioAttributes.Builder()
                .SetUsage(C.UsageMedia)!
                .SetContentType(C.AudioContentTypeSpeech)!
                .Build()!;
            exoPlayer.SetAudioAttributes(audioAttributes, true);

            // 通知タップ時に MainActivity を前面表示するインテント
            var openAppIntent = new Intent(this, typeof(MainActivity));
            openAppIntent.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);
            var openAppPendingIntent = PendingIntent.GetActivity(
                this,
                0,
                openAppIntent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;

            // 通知の左右スロットへ「先頭にスキップ」「停止」を割り当て
            var previousButton = new CommandButton.Builder(CommandButton.IconPrevious)
                .SetDisplayName("先頭にスキップ")!
                .SetPlayerCommand(PlayerConsts.CommandSeekToPrevious)!
                .SetSlots(CommandButton.SlotBack)!
                .Build()!;

            var stopButton = new CommandButton.Builder(CommandButton.IconStop)
                .SetDisplayName("停止")!
                .SetPlayerCommand(PlayerConsts.CommandStop)!
                .SetSlots(CommandButton.SlotForward)!
                .Build()!;

            _mediaSession = new MediaSession.Builder(this, new SingleTrackForwardingPlayer(exoPlayer))
                .SetCallback(new SessionCallback())!
                .SetSessionActivity(openAppPendingIntent)!
                .SetMediaButtonPreferences([previousButton, stopButton])!
                .Build();
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "MediaNotificationService (Media3) の初期化処理中にエラーが発生しました。");
            StopSelf();
        }
    }

    /// <summary>
    /// コントローラ接続時の MediaSession 返却
    /// </summary>
    public override MediaSession? OnGetSession(MediaSession.ControllerInfo? controllerInfo) => _mediaSession;

    /// <summary>
    /// タスク削除時の停止およびクリーンアップ処理
    /// </summary>
    public override void OnTaskRemoved(Intent? rootIntent)
    {
        _mediaSession?.Player?.Stop();
        StopSelf();
    }

    /// <summary>
    /// サービス破棄時のリソース解放処理
    /// </summary>
    public override void OnDestroy()
    {
        AppLog.Debug("MediaNotificationService (Media3) を破棄します。");

        if (_mediaSession is not null)
        {
            _mediaSession.Player?.Release();
            _mediaSession.Release();
            _mediaSession.Dispose();
            _mediaSession = null;
        }

        base.OnDestroy();
    }

    /// <summary>
    /// 接続コントローラへ公開するコマンドを単一トラック向けに制限するセッションコールバック
    /// </summary>
    private sealed class SessionCallback : Java.Lang.Object, MediaSession.ICallback
    {
        public MediaSession.ConnectionResult? OnConnect(
            MediaSession? session,
            MediaSession.ControllerInfo? controller)
        {
            var playerCommands = MediaSession.ConnectionResult.DefaultPlayerCommands!
                .BuildUpon()!
                .RemoveAll(DisabledCommands)!
                .Build()!;

            return new MediaSession.ConnectionResult.AcceptedResultBuilder(session!, controller!)
                .SetAvailablePlayerCommands(playerCommands)!
                .Build();
        }
    }

    /// <summary>
    /// 単一トラック再生向けに「先頭へスキップ」と「停止（アイテムクリア）」を調整する ForwardingPlayer
    /// </summary>
    private sealed class SingleTrackForwardingPlayer(IPlayer player) : ForwardingPlayer(player)
    {
        /// <summary>
        /// 次トラック移動コマンドを除外し、先頭戻しと停止を常に公開する
        /// </summary>
        public override PlayerCommands AvailableCommands =>
            base.AvailableCommands!
                .BuildUpon()!
                .RemoveAll(DisabledCommands)!
                .Add(PlayerConsts.CommandSeekToPrevious)!
                .Add(PlayerConsts.CommandStop)!
                .Build()!;

        /// <summary>
        /// コマンド利用可否の判定
        /// </summary>
        public override bool IsCommandAvailable(int command) =>
            DisabledCommands.Contains(command)
                ? false
                : command is PlayerConsts.CommandSeekToPrevious or PlayerConsts.CommandStop
                    || base.IsCommandAvailable(command);

        /// <summary>
        /// 「前へ」操作を常に現在トラックの先頭シークとして処理する
        /// </summary>
        public override void SeekToPrevious() => SeekTo(0);

        /// <summary>
        /// 停止時にメディアアイテムもクリアし、通知を確実に消去する
        /// </summary>
        public override void Stop()
        {
            base.Stop();
            base.ClearMediaItems();
        }
    }
}
