using Android.Content;
using AndroidX.Core.Content;
using AndroidX.Media3.Common;
using AndroidX.Media3.Session;
using Google.Common.Util.Concurrent;
using AndroidApplication = Android.App.Application;
using PlayerConsts = AndroidX.Media3.Common.BasePlayer.InterfaceConsts;

namespace AiTools.Platforms.Android.Services;

/// <summary>
/// Androidプラットフォームにおける音声再生機能の提供（Media3 MediaController 経由）
/// </summary>
public class AudioPlaybackService(AudioPlaybackDependencies deps) :
    AudioPlaybackServiceBase(deps)
{
    /// <summary>
    /// MediaSessionService との接続 Future
    /// </summary>
    private IListenableFuture? _controllerFuture;

    /// <summary>
    /// MediaSessionService 上のプレイヤーを操作するコントローラ
    /// </summary>
    private MediaController? _mediaController;

    /// <summary>
    /// プレイヤーイベントリスナー
    /// </summary>
    private PlayerListener? _listener;

    /// <summary>
    /// プレイヤー（MediaController）の初期化・接続処理
    /// </summary>
    protected override Task InitializePlayerInternalAsync() => ConnectControllerAsync();

    /// <summary>
    /// MediaNotificationService (MediaSessionService) への MediaController 接続を確立する
    /// </summary>
    private async Task ConnectControllerAsync()
    {
        if (_mediaController is { IsConnected: true })
        {
            return;
        }

        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            ReleaseControllerOnMainThread();

            var context = AndroidApplication.Context;
            var componentName = new ComponentName(context, Java.Lang.Class.FromType(typeof(MediaNotificationService)));
            var sessionToken = new SessionToken(context, componentName);

            var future = new MediaController.Builder(context, sessionToken).BuildAsync()!;
            _controllerFuture = future;

            var executor = context.MainExecutor;
            future.AddListener(new Java.Lang.Runnable(() =>
            {
                try
                {
                    if (IsDisposed)
                    {
                        ReleaseControllerOnMainThread();
                        tcs.TrySetCanceled();
                        return;
                    }

                    var controller = (MediaController)future.Get()!;
                    _mediaController = controller;
                    _listener = new PlayerListener(this);
                    controller.AddListener(_listener);
                    tcs.TrySetResult();
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
            }), executor);
        });

        await tcs.Task;
    }

    /// <summary>
    /// 接続済み MediaController に対する操作をメインスレッドで安全に実行する
    /// </summary>
    private Task InvokeOnControllerAsync(Action<MediaController> action) =>
        MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (IsDisposed || _mediaController is not { IsConnected: true } controller)
            {
                return;
            }

            action(controller);
        });

    /// <summary>
    /// 音声ファイルの再生開始処理
    /// </summary>
    protected override async Task PlayInternalAsync(string audioPath)
    {
        await ConnectControllerAsync();

        await InvokeOnControllerAsync(controller =>
        {
            // 通知表示用メタデータ（タイトル・アーティスト）を含めてメディアアイテムを構築
            var title = CurrentRequest?.Title ?? DefaultAudio.Title;
            var metadata = new MediaMetadata.Builder()
                .SetTitle(title)!
                .SetArtist(DefaultAudio.Artist)!
                .Build()!;

            var mediaItem = new MediaItem.Builder()
                .SetUri(global::Android.Net.Uri.FromFile(new Java.IO.File(audioPath)))!
                .SetMediaMetadata(metadata)!
                .Build()!;

            controller.SetMediaItem(mediaItem);
            controller.Prepare();
            controller.Play();
        });
    }

    /// <summary>
    /// 再生の一時停止処理
    /// </summary>
    protected override Task PauseInternalAsync() => InvokeOnControllerAsync(c => c.Pause());

    /// <summary>
    /// 一時停止からの再生再開処理
    /// </summary>
    protected override Task ResumeInternalAsync() => InvokeOnControllerAsync(c => c.Play());

    /// <summary>
    /// 再生の停止処理
    /// </summary>
    protected override Task StopInternalAsync() => InvokeOnControllerAsync(c => c.Stop());

    /// <summary>
    /// 再生位置の変更処理
    /// </summary>
    protected override Task SeekInternalAsync(double position) =>
        InvokeOnControllerAsync(c => c.SeekTo((long)(position * 1000)));

    /// <summary>
    /// 再生速度の設定処理
    /// </summary>
    protected override Task SetPlaybackRateInternalAsync(double rate) =>
        InvokeOnControllerAsync(c => c.PlaybackParameters = new PlaybackParameters((float)rate));

    /// <summary>
    /// 再生位置更新タイマーのイベントハンドラ
    /// </summary>
    protected override Task OnPositionTimerElapsedAsync() =>
        MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (_mediaController is not { IsConnected: true } controller || CurrentState != PlayerState.Playing)
            {
                return;
            }

            CurrentPosition = controller.CurrentPosition / 1000.0;
            await RaisePositionChangedAsync();
        });

    /// <summary>
    /// プレイヤーの現在状態と総再生時間をサービス側へ同期する処理
    /// </summary>
    private async Task SyncPlayerStateAsync()
    {
        if (IsDisposed || _mediaController is not { IsConnected: true } controller)
        {
            return;
        }

        var playbackState = controller.PlaybackState;
        if (playbackState == PlayerConsts.StateEnded)
        {
            // 再生終了処理は HandlePlayEndedInternalAsync に一本化
            return;
        }

        var isPlaying = controller.IsPlaying;
        var durationMs = controller.Duration;

        PlayerState newState = playbackState switch
        {
            PlayerConsts.StateBuffering => PlayerState.Loading,
            PlayerConsts.StateReady => isPlaying ? PlayerState.Playing : PlayerState.Paused,
            _ => PlayerState.Idle
        };

        // 再生準備完了時における総再生時間の通知（未確定値・負値を除外）
        if (playbackState == PlayerConsts.StateReady && durationMs != C.TimeUnset && durationMs >= 0)
        {
            await NotifyDurationChangedInternalAsync(durationMs / 1000.0);
        }

        await NotifyStateChangedInternalAsync(newState);
    }

    /// <summary>
    /// プレイヤーの状態変化のハンドリング
    /// </summary>
    private async Task HandlePlaybackStateChanged(int playbackState)
    {
        if (IsDisposed || _mediaController is not { IsConnected: true } controller)
        {
            return;
        }

        // 再生終了時の後続処理（停止・通知送出は基底側へ一本化）
        if (playbackState == PlayerConsts.StateEnded)
        {
            await HandlePlayEndedInternalAsync();
            return;
        }

        // 通知の停止ボタン等により外部から停止（Idle＋アイテムクリア）された場合、アプリ側状態もクリア
        if (playbackState == PlayerConsts.StateIdle &&
            controller.MediaItemCount == 0 &&
            CurrentAudioId is { } activeId)
        {
            _ = StopIfActiveAsync(activeId);
            return;
        }

        await SyncPlayerStateAsync();
    }

    /// <summary>
    /// 通知シークバー・先頭スキップ等による再生位置ジャンプの即時同期
    /// </summary>
    private async Task HandlePositionDiscontinuity(PlayerPositionInfo? newPosition, int reason)
    {
        if (IsDisposed || newPosition is null || reason != PlayerConsts.DiscontinuityReasonSeek)
        {
            return;
        }

        var positionSec = newPosition.PositionMs / 1000.0;
        if (Math.Abs(CurrentPosition - positionSec) <= 0.05)
        {
            return;
        }

        CurrentPosition = positionSec;
        await RaisePositionChangedAsync();
    }

    /// <summary>
    /// メインスレッド上で MediaController と接続 Future を解放する
    /// </summary>
    private void ReleaseControllerOnMainThread()
    {
        var controller = _mediaController;
        var listener = _listener;
        var future = _controllerFuture;
        _mediaController = null;
        _listener = null;
        _controllerFuture = null;

        try
        {
            if (controller is not null)
            {
                if (listener is not null)
                {
                    controller.RemoveListener(listener);
                }

                if (controller.IsConnected)
                {
                    controller.Stop();
                }
            }

            listener?.Dispose();

            if (future is not null)
            {
                MediaController.ReleaseFuture(future);
            }
        }
        catch (Exception ex)
        {
            AppLog.Warning(ex, "Android MediaController のリソース解放中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// リソースの解放処理
    /// </summary>
    protected override void DisposeManagedResources()
    {
        if (MainThread.IsMainThread)
        {
            ReleaseControllerOnMainThread();
        }
        else
        {
            MainThread.BeginInvokeOnMainThread(ReleaseControllerOnMainThread);
        }
    }

    /// <summary>
    /// Media3 プレイヤーの各種イベントを検知するリスナークラス
    /// </summary>
    private sealed class PlayerListener(AudioPlaybackService service) : Java.Lang.Object, IPlayerListener
    {
        public async void OnPlaybackStateChanged(int playbackState)
        {
            try
            {
                await service.HandlePlaybackStateChanged(playbackState);
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "OnPlaybackStateChanged 処理中にエラーが発生しました。");
            }
        }

        public async void OnPlayerError(PlaybackException? error)
        {
            try
            {
                if (!service.IsDisposed)
                {
                    await service.HandlePlayerErrorAsync(error);
                }
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "OnPlayerError 処理中にエラーが発生しました。");
            }
        }

        public async void OnIsPlayingChanged(bool isPlaying)
        {
            try
            {
                await service.SyncPlayerStateAsync();
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "OnIsPlayingChanged 処理中にエラーが発生しました。");
            }
        }

        public async void OnPositionDiscontinuity(
            PlayerPositionInfo? oldPosition,
            PlayerPositionInfo? newPosition,
            int reason)
        {
            try
            {
                await service.HandlePositionDiscontinuity(newPosition, reason);
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "OnPositionDiscontinuity 処理中にエラーが発生しました。");
            }
        }
    }
}
