using AndroidX.Media3.Common;
using AndroidX.Media3.ExoPlayer;
using AndroidApplication = Android.App.Application;
using AndroidLooper = Android.OS.Looper;
using AndroidHandler = Android.OS.Handler;

namespace AiTools.Platforms.Android.Services;

/// <summary>
/// Androidプラットフォームにおける音声再生機能の提供
/// </summary>
public class AudioPlaybackService(AudioPlaybackDependencies deps) :
    AudioPlaybackServiceBase(deps)
{
    /// <summary>
    /// ExoPlayerのインスタンス
    /// </summary>
    private IExoPlayer? _exoPlayer;

    /// <summary>
    /// ExoPlayerのイベントリスナー
    /// </summary>
    private ExoPlayerListener? _listener;

    /// <summary>
    /// 無操作時の自動停止タイマー
    /// </summary>
    private System.Threading.Timer? _autoStopTimer;

    /// <summary>
    /// ExoPlayerの停止状態を示す定数
    /// </summary>
    private const int ExoStateIdle = 1;

    /// <summary>
    /// ExoPlayerのバッファリング状態を示す定数
    /// </summary>
    private const int ExoStateBuffering = 2;

    /// <summary>
    /// ExoPlayerの再生可能状態を示す定数
    /// </summary>
    private const int ExoStateReady = 3;

    /// <summary>
    /// ExoPlayerの再生終了状態を示す定数
    /// </summary>
    private const int ExoStateEnded = 4;

    /// <summary>
    /// ExoPlayerのインスタンスの取得
    /// </summary>
    public IExoPlayer? ExoPlayer => _exoPlayer;

    /// <summary>
    /// メインスレッドでの非同期処理の実行
    /// </summary>
    private static async Task InvokeOnMainThreadAsync(Func<Task> asyncAction)
    {
        // メインスレッド実行時の直接処理
        if (AndroidLooper.MyLooper() == AndroidLooper.MainLooper)
        {
            await asyncAction();
        }
        // 他スレッドからのメインスレッドへのディスパッチ処理
        else
        {
            var tcs = new TaskCompletionSource();
            using var handler = new AndroidHandler(AndroidLooper.MainLooper!);
            handler.Post(async () =>
            {
                try
                {
                    await asyncAction();
                    tcs.SetResult();
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            });
            await tcs.Task;
        }
    }

    /// <summary>
    /// 再生速度の変更の通知
    /// </summary>
    internal async Task UpdatePlaybackRateCache(double speed)
    {
        // 再生速度変更通知の実行
        await InvokeOnMainThreadAsync(async () =>
        {
            await NotifyPlaybackRateChangedInternalAsync(speed);
        });
    }

    /// <summary>
    /// プレイヤーの初期化処理
    /// </summary>
    protected override async Task InitializePlayerInternalAsync()
    {
        // 初期化済みの判定
        if (_exoPlayer is not null)
        {
            return;
        }

        // メインスレッドでのプレイヤー生成と設定
        await InvokeOnMainThreadAsync(async () =>
        {
            var context = AndroidApplication.Context;

            // プレイヤーインスタンスの構築
            _exoPlayer = new ExoPlayerBuilder(context)
                .SetLooper(AndroidLooper.MainLooper!)!
                .Build();

            // オーディオ属性の設定
            var audioAttributes = new AudioAttributes.Builder()
                .SetUsage(C.UsageMedia)!
                .SetContentType(C.AudioContentTypeSpeech)!
                .Build();

            _exoPlayer?.SetAudioAttributes(audioAttributes, true);

            // イベントリスナーの登録
            _listener = new ExoPlayerListener(this);
            _exoPlayer?.AddListener(_listener);
        });
    }

    /// <summary>
    /// 音声ファイルの再生開始処理
    /// </summary>
    protected override async Task PlayInternalAsync(string wavPath)
    {
        // プレイヤーの初期化状態の確認
        if (_exoPlayer is null)
        {
            throw new InvalidOperationException("プレイヤーが初期化されていません。");
        }

        // 再生準備と開始処理
        await InvokeOnMainThreadAsync(async () =>
        {
            // メディアアイテムの構築
            var mediaItem = new MediaItem.Builder()
                .SetUri(global::Android.Net.Uri.FromFile(new Java.IO.File(wavPath)))!
                .Build();

            // 再生ソースの設定と準備
            _exoPlayer.SetMediaItem(mediaItem);
            _exoPlayer.Prepare();

            // 再生開始とサービスの起動
            _exoPlayer.Play();
            StartAndroidService();
        });
    }

    /// <summary>
    /// 再生の一時停止処理
    /// </summary>
    protected override async Task PauseInternalAsync()
    {
        // 一時停止と自動停止用のタイマー監視の開始
        await InvokeOnMainThreadAsync(async () =>
        {
            _exoPlayer?.Pause();
        });
    }

    /// <summary>
    /// 一時停止からの再生再開処理
    /// </summary>
    protected override async Task ResumeInternalAsync()
    {
        // 自動停止タイマーの解除と再生再開
        await InvokeOnMainThreadAsync(async () =>
        {
            _exoPlayer?.Play();
            StartAndroidService();
        });
    }

    /// <summary>
    /// 再生の停止処理
    /// </summary>
    protected override async Task StopInternalAsync()
    {
        // 自動停止タイマーの解除と再生停止
        await InvokeOnMainThreadAsync(async () =>
        {
            _exoPlayer?.Stop();
            StopAndroidService();
        });
    }

    /// <summary>
    /// 再生位置の変更処理
    /// </summary>
    protected override async Task SeekInternalAsync(double position)
    {
        // ミリ秒単位でのシーク位置の設定
        await InvokeOnMainThreadAsync(async () =>
        {
            _exoPlayer?.SeekTo((long)(position * 1000));
        });
    }

    /// <summary>
    /// 再生速度の設定処理
    /// </summary>
    protected override async Task SetPlaybackRateInternalAsync(double rate)
    {
        // プレイヤーに対する再生速度の適用
        await InvokeOnMainThreadAsync(async () =>
        {
            if (_exoPlayer is null)
            {
                return;
            }
            _exoPlayer.PlaybackParameters = new PlaybackParameters((float)rate);
        });
    }

    /// <summary>
    /// 再生位置更新タイマーのイベントハンドラ
    /// </summary>
    protected override async Task OnPositionTimerElapsedAsync()
    {
        // 再生中における現在位置の取得と通知
        await InvokeOnMainThreadAsync(async () =>
        {
            if (_exoPlayer is null)
            {
                return;
            }

            if (CurrentState == PlayerState.Playing)
            {
                CurrentPosition = _exoPlayer.CurrentPosition / 1000.0;
                await RaisePositionChangedAsync();
            }
        });
    }

    /// <summary>
    /// プレイヤーの状態変化のハンドリング
    /// </summary>
    private async Task HandlePlaybackStateChanged(int playbackState)
    {
        try
        {
            // 有効性の確認
            if (IsDisposed || ExoPlayer is null)
            {
                return;
            }

            // 内部再生状態へのマッピング
            PlayerState newState = playbackState switch
            {
                ExoStateBuffering => PlayerState.Loading,
                ExoStateReady => ExoPlayer.PlayWhenReady ? PlayerState.Playing : PlayerState.Paused,
                ExoStateIdle => PlayerState.Idle,
                ExoStateEnded => PlayerState.Idle,
                _ => PlayerState.Idle
            };

            // 再生準備完了時における総再生時間の通知
            if (playbackState == ExoStateReady)
            {
                await NotifyDurationChangedInternalAsync(ExoPlayer.Duration / 1000.0);
            }

            // 状態変更の通知
            if (CurrentState != newState)
            {
                await NotifyStateChangedInternalAsync(newState);
            }

            // 再生終了時の後続処理
            if (playbackState == ExoStateEnded)
            {
                await HandlePlayEndedInternalAsync();
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Android ExoPlayerの状態変更ハンドリング中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// プレイヤーエラーのハンドリング
    /// </summary>
    private async Task HandlePlayerError(PlaybackException? error)
    {
        try
        {
            // 有効性の確認
            if (IsDisposed)
            {
                return;
            }

            // エラー通知と自動停止タイマーの始動
            await HandlePlayerErrorAsync(error);
            StartAutoStopTimer();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Android ExoPlayerのエラーハンドリング処理中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// 自動停止タイマーの解除処理
    /// </summary>
    private void ResetAutoStopTimer()
    {
        // タイマーの停止設定
        _autoStopTimer?.Change(Timeout.Infinite, Timeout.Infinite);
    }

    /// <summary>
    /// 自動停止タイマーの開始処理
    /// </summary>
    private void StartAutoStopTimer()
    {
        // 既存タイマーの解除
        ResetAutoStopTimer();

        // 設定情報の取得と検証
        var minutes = Deps.SettingsService.GetCurrentSettings().Playback.AutoStopMinutes;
        if (minutes <= 0)
        {
            return;
        }

        Logger.LogDebug("自動停止タイマーを設定します。時間: {Minutes} 分", minutes);

        // タイマーの構築または再設定
        if (_autoStopTimer is null)
        {
            _autoStopTimer = new System.Threading.Timer(OnAutoStopTimerCallback, null, TimeSpan.FromMinutes(minutes), Timeout.InfiniteTimeSpan);
        }
        else
        {
            _autoStopTimer.Change(TimeSpan.FromMinutes(minutes), Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>
    /// 自動停止タイマーのコールバック処理
    /// </summary>
    private async void OnAutoStopTimerCallback(object? state)
    {
        try
        {
            // 有効性の確認
            if (IsDisposed)
            {
                return;
            }

            Logger.LogInformation("自動停止待機時間によって再生サービスを停止しました。");

            // メインスレッドでの再生停止処理
            await InvokeOnMainThreadAsync(StopAsync);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "自動停止タイマーのコールバック処理中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// バックグラウンドでの音声通知サービスの起動
    /// </summary>
    private void StartAndroidService()
    {
        try
        {
            // フォアグラウンドサービスの開始
            var context = AndroidApplication.Context;
            var intent = new global::Android.Content.Intent(context, typeof(MediaNotificationService));
            context.StartForegroundService(intent);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "音声通知サービスの起動に失敗しました。");
        }
    }

    /// <summary>
    /// バックグラウンドでの音声通知サービスの停止
    /// </summary>
    private void StopAndroidService()
    {
        try
        {
            // サービスの停止
            var context = AndroidApplication.Context;
            var intent = new global::Android.Content.Intent(context, typeof(MediaNotificationService));
            context.StopService(intent);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "音声通知サービスの停止処理中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// リソースの解放処理
    /// </summary>
    protected override void DisposeManagedResources()
    {
        // タイマーの解放
        ResetAutoStopTimer();
        _autoStopTimer?.Dispose();
        _autoStopTimer = null;

        // プレイヤーとリスナーの解放
        if (_exoPlayer is not null)
        {
            if (_listener is not null)
            {
                _exoPlayer.RemoveListener(_listener);
                _listener.Dispose();
                _listener = null;
            }
            _exoPlayer.Release();
            _exoPlayer = null;
        }
    }

    /// <summary>
    /// 再生中フラグの変更にともなう処理
    /// </summary>
    public async Task HandleIsPlayingChanged(bool isPlaying)
    {
        try
        {
            // 有効性の確認
            if (IsDisposed || _exoPlayer is null)
            {
                return;
            }

            // 再生状態の同期処理
            if (isPlaying && CurrentState != PlayerState.Playing)
            {
                await NotifyStateChangedInternalAsync(PlayerState.Playing);
            }
            else if (!isPlaying && CurrentState == PlayerState.Playing)
            {
                await NotifyStateChangedInternalAsync(PlayerState.Paused);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "HandleIsPlayingChangedの処理中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// 再生状態の変更通知の内部処理
    /// </summary>
    protected override async Task NotifyStateChangedInternalAsync(PlayerState newState)
    {
        // 基底クラスの状態更新処理
        await base.NotifyStateChangedInternalAsync(newState);

        // 自動停止タイマーの管理
        if (newState == PlayerState.Playing)
        {
            ResetAutoStopTimer();
        }
        else
        {
            StartAutoStopTimer();
        }
    }

    /// <summary>
    /// ExoPlayerの各種イベントを検知するリスナークラス
    /// </summary>
    private class ExoPlayerListener(AudioPlaybackService service) : Java.Lang.Object, IPlayerListener
    {
        /// <summary>
        /// 音声再生サービスインスタンス
        /// </summary>
        private readonly AudioPlaybackService _service = service;

        /// <summary>
        /// 再生状態変更時のイベントハンドラ
        /// </summary>
        public async void OnPlaybackStateChanged(int playbackState)
        {
            // サービス側への状態変更の委譲
            try
            {
                await _service.HandlePlaybackStateChanged(playbackState);
            }
            catch (Exception ex)
            {
                _service.Logger.LogError(ex, "OnPlaybackStateChanged 処理中にエラーが発生しました。");
            }
        }

        /// <summary>
        /// プレイヤーエラー発生時のイベントハンドラ
        /// </summary>
        public async void OnPlayerError(PlaybackException? error)
        {
            // サービス側へのエラー処理の委譲
            try
            {
                await _service.HandlePlayerError(error);
            }
            catch (Exception ex)
            {
                _service.Logger.LogError(ex, "OnPlayerError 処理中にエラーが発生しました。");
            }
        }

        /// <summary>
        /// 再生パラメータ変更時のイベントハンドラ
        /// </summary>
        public async void OnPlaybackParametersChanged(PlaybackParameters? playbackParameters)
        {
            // 有効性の確認
            if (playbackParameters is null)
            {
                return;
            }

            // 速度情報のキャッシュ更新
            try
            {
                await _service.UpdatePlaybackRateCache(playbackParameters.Speed);
            }
            catch (Exception ex)
            {
                _service.Logger.LogError(ex, "OnPlaybackParametersChanged 処理中にエラーが発生しました。");
            }
        }

        /// <summary>
        /// 再生中フラグ変更時のイベントハンドラ
        /// </summary>
        public async void OnIsPlayingChanged(bool isPlaying)
        {
            // サービス側への再生中状態変更の委譲
            try
            {
                await _service.HandleIsPlayingChanged(isPlaying);
            }
            catch (Exception ex)
            {
                _service.Logger.LogError(ex, "OnIsPlayingChanged 処理中にエラーが発生しました。");
            }
        }
    }
}