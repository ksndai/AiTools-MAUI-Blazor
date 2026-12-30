using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage;
using WindowsMediaPlayer = Windows.Media.Playback.MediaPlayer;

namespace AiTools.Platforms.Windows.Services;

/// <summary>
/// Windowsプラットフォームにおける音声再生機能の提供
/// </summary>
public partial class AudioPlaybackService(AudioPlaybackDependencies deps) :
    AudioPlaybackServiceBase(deps)
{
    /// <summary>
    /// Windowsシステム用のメディアプレイヤーインスタンス
    /// </summary>
    private WindowsMediaPlayer? _mediaPlayer;

    /// <summary>
    /// プレイヤーの初期化処理
    /// </summary>
    protected override Task InitializePlayerInternalAsync()
    {
        // 初期化済みの確認
        if (_mediaPlayer is not null)
        {
            return Task.CompletedTask;
        }

        // プレイヤーインスタンスの生成と属性設定
        _mediaPlayer = new WindowsMediaPlayer
        {
            AudioCategory = MediaPlayerAudioCategory.Media
        };

        // 各種イベントハンドラの登録
        _mediaPlayer.PlaybackSession.PlaybackStateChanged += OnPlaybackStateChanged;
        _mediaPlayer.PlaybackSession.NaturalDurationChanged += OnNaturalDurationChanged;
        _mediaPlayer.MediaEnded += OnMediaEnded;
        _mediaPlayer.MediaFailed += OnMediaFailed;

        return Task.CompletedTask;
    }

    /// <summary>
    /// 音声ファイルの再生開始処理
    /// </summary>
    protected override async Task PlayInternalAsync(string audioPath)
    {
        if (_mediaPlayer is null)
        {
            throw new InvalidOperationException("プレイヤーが初期化されていません。");
        }

        var storageFile = await StorageFile.GetFileFromPathAsync(audioPath);
        var mediaSource = MediaSource.CreateFromStorageFile(storageFile);

        // システム表示用の各種メタデータの設定
        var playbackItem = new MediaPlaybackItem(mediaSource);
        var displayProperties = playbackItem.GetDisplayProperties();
        displayProperties.Type = global::Windows.Media.MediaPlaybackType.Music;
        displayProperties.MusicProperties.Title = CurrentRequest?.Title ?? DefaultAudio.Title;
        displayProperties.MusicProperties.Artist = DefaultAudio.Artist;
        playbackItem.ApplyDisplayProperties(displayProperties);

        // メディアソースの適用と再生開始
        _mediaPlayer.Source = playbackItem;

        _mediaPlayer.Play();
    }

    /// <summary>
    /// 再生の一時停止処理
    /// </summary>
    protected override Task PauseInternalAsync()
    {
        // 一時停止処理の呼び出し
        _mediaPlayer?.Pause();
        return Task.CompletedTask;
    }

    /// <summary>
    /// 一時停止からの再生再開処理
    /// </summary>
    protected override Task ResumeInternalAsync()
    {
        // 再開処理の呼び出し
        _mediaPlayer?.Play();
        return Task.CompletedTask;
    }

    /// <summary>
    /// 再生の停止処理
    /// </summary>
    protected override Task StopInternalAsync()
    {
        // 再生ソースの初期化による停止
        _mediaPlayer?.Source = null;
        return Task.CompletedTask;
    }

    /// <summary>
    /// 再生位置の変更処理
    /// </summary>
    protected override Task SeekInternalAsync(double position)
    {
        // 再生位置の設定
        _mediaPlayer?.PlaybackSession.Position = TimeSpan.FromSeconds(position);
        return Task.CompletedTask;
    }

    /// <summary>
    /// 再生速度の設定処理
    /// </summary>
    protected override Task SetPlaybackRateInternalAsync(double rate)
    {
        // 再生パラメータへの適用
        _mediaPlayer?.PlaybackSession.PlaybackRate = rate;
        return Task.CompletedTask;
    }

    /// <summary>
    /// 再生位置更新タイマーのイベントハンドラ
    /// </summary>
    protected override async Task OnPositionTimerElapsedAsync()
    {
        // プレイヤー有効性の確認（Dispose競合対策のためローカル参照に保持）
        var mediaPlayer = _mediaPlayer;
        if (mediaPlayer is null || IsDisposed)
        {
            return;
        }

        // 再生中における現在位置の更新と通知
        if (CurrentState == PlayerState.Playing)
        {
            CurrentPosition = mediaPlayer.PlaybackSession.Position.TotalSeconds;
            await RaisePositionChangedAsync();
        }
    }

    /// <summary>
    /// プレイヤー状態変更イベントのハンドラ
    /// </summary>
    private async void OnPlaybackStateChanged(MediaPlaybackSession sender, object args)
    {
        try
        {
            // 有効性の確認
            if (IsDisposed)
            {
                return;
            }

            // 内部定義の状態へのマッピング
            PlayerState newState = sender.PlaybackState switch
            {
                MediaPlaybackState.Playing => PlayerState.Playing,
                MediaPlaybackState.Paused => PlayerState.Paused,
                MediaPlaybackState.Opening or MediaPlaybackState.Buffering => PlayerState.Loading,
                _ => PlayerState.Idle
            };

            // 状態更新通知の送信
            await NotifyStateChangedInternalAsync(newState);
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                AppLog.Error(ex, "Windows MediaPlayerの状態変更ハンドリング中にエラーが発生しました。");
            }
        }
    }

    /// <summary>
    /// 総再生時間変更イベントのハンドラ
    /// </summary>
    private async void OnNaturalDurationChanged(MediaPlaybackSession sender, object args)
    {
        try
        {
            // 有効性の確認
            if (IsDisposed)
            {
                return;
            }

            // 未確定値（TimeSpan.MaxValue）や負値は無視
            var duration = sender.NaturalDuration;
            if (duration == TimeSpan.MaxValue || duration < TimeSpan.Zero)
            {
                return;
            }

            // 総再生時間の通知
            await NotifyDurationChangedInternalAsync(duration.TotalSeconds);
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                AppLog.Error(ex, "Windows MediaPlayerの総再生時間変更ハンドリング中にエラーが発生しました。");
            }
        }
    }

    /// <summary>
    /// メディア再生完了イベントのハンドラ
    /// </summary>
    private async void OnMediaEnded(WindowsMediaPlayer sender, object args)
    {
        try
        {
            // 有効性の確認
            if (IsDisposed)
            {
                return;
            }
            // 再生完了にともなう後処理の呼び出し
            await HandlePlayEndedInternalAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                AppLog.Error(ex, "Windows MediaPlayerの再生完了ハンドリング中にエラーが発生しました。");
            }
        }
    }

    /// <summary>
    /// メディア再生エラーイベントのハンドラ
    /// </summary>
    private async void OnMediaFailed(WindowsMediaPlayer sender, MediaPlayerFailedEventArgs args)
    {
        try
        {
            // 有効性の確認
            if (IsDisposed)
            {
                return;
            }

            // エラー情報の生成と通知処理の実行
            var exception = new Exception($"Playback failed: {args.Error} - {args.ErrorMessage}");
            await HandlePlayerErrorAsync(exception);
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                AppLog.Error(ex, "Windows MediaPlayerのエラーハンドリング中にエラーが発生しました。");
            }
        }
    }

    /// <summary>
    /// リソースの解放処理
    /// </summary>
    protected override void DisposeManagedResources()
    {
        // リソース解放とイベントハンドラの解除
        if (_mediaPlayer is not null)
        {
            _mediaPlayer.PlaybackSession.PlaybackStateChanged -= OnPlaybackStateChanged;
            _mediaPlayer.PlaybackSession.NaturalDurationChanged -= OnNaturalDurationChanged;
            _mediaPlayer.MediaEnded -= OnMediaEnded;
            _mediaPlayer.MediaFailed -= OnMediaFailed;
            _mediaPlayer.Dispose();
            _mediaPlayer = null;
        }
    }
}