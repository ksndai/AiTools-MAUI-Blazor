namespace AiTools.Services.Base;

/// <summary>
/// 各プラットフォーム共通の音声再生制御ロジックの提供を行う抽象基底クラス
/// </summary>
public abstract class AudioPlaybackServiceBase : IAudioPlaybackService, IDisposable
{
    /// <summary>
    /// 音声再生サービスで必要となる依存関係を保持するコンテナクラス
    /// </summary>
    protected AudioPlaybackDependencies Deps { get; init; }

    /// <summary>
    /// キャッシュ済みロガーインスタンス
    /// </summary>
    private ILogger? _logger;

    /// <summary>
    /// ログ出力処理用ロガー
    /// </summary>
    protected ILogger Logger => _logger ??= Deps.LoggerFactory.CreateLogger(GetType());

    /// <summary>
    /// 再生処理排他制御用セマフォ
    /// </summary>
    protected readonly SemaphoreSlim PlaybackSemaphore = new(1, 1);

    /// <summary>
    /// 再生位置監視用タイマー
    /// </summary>
    protected readonly System.Timers.Timer PositionTimer;

    /// <summary>
    /// リソース破棄状態管理フラグ（0: 有効, 1: 破棄済み）
    /// </summary>
    private int _isDisposed;

    /// <summary>
    /// リソース破棄状態
    /// </summary>
    protected bool IsDisposed => Volatile.Read(ref _isDisposed) != 0;

    /// <summary>
    /// 現在の再生状態
    /// </summary>
    public PlayerState CurrentState { get; protected set; } = PlayerState.Idle;

    /// <summary>
    /// 現在の再生位置
    /// </summary>
    public double CurrentPosition { get; protected set; }

    /// <summary>
    /// 音声データの総再生時間
    /// </summary>
    public double Duration { get; protected set; }

    /// <summary>
    /// 現在の再生速度
    /// </summary>
    public double CurrentPlaybackRate { get; protected set; } = 1.0;

    /// <summary>
    /// 再生中音声の識別子
    /// </summary>
    protected Guid? CurrentAudioId => CurrentRequest?.AudioId;

    /// <summary>
    /// 現在の音声再生要求情報
    /// </summary>
    protected AudioPlayRequest? CurrentRequest;

    /// <summary>
    /// 再生状態変化時の非同期イベント
    /// </summary>
    public event Func<Task>? OnStateChanged;

    /// <summary>
    /// 再生開始時の非同期イベント
    /// </summary>
    public event Func<Task>? OnPlayStarted;

    /// <summary>
    /// 停止時の非同期イベント
    /// </summary>
    public event Func<Task>? OnStopped;

    /// <summary>
    /// 再生完了時の非同期イベント
    /// </summary>
    public event Func<Task>? OnPlayEnded;

    /// <summary>
    /// 再生位置変更時の非同期イベント
    /// </summary>
    public event Func<Task>? OnPositionChanged;

    /// <summary>
    /// 現在再生の準備を行っている最中かどうか
    /// </summary>
    private bool _isPreparing = false;

    /// <summary>
    /// コンストラクタによる各依存サービスと再生位置監視タイマーの初期化処理
    /// </summary>
    protected AudioPlaybackServiceBase(AudioPlaybackDependencies deps)
    {
        Deps = deps;

        // 再生位置監視タイマーの生成とイベントの購読
        PositionTimer = new System.Timers.Timer(500);
        PositionTimer.Elapsed += OnPositionTimerElapsedInternal;
    }

    /// <summary>
    /// プレイヤーの初期化処理
    /// </summary>
    public async Task InitializePlayerAsync()
    {
        await InitializePlayerInternalAsync();
    }

    /// <summary>
    /// セマフォによる排他制御下で非同期処理を実行
    /// </summary>
    private async Task RunLockedAsync(Func<Task> action)
    {
        if (IsDisposed)
        {
            return;
        }

        try
        {
            await PlaybackSemaphore.WaitAsync();
        }
        catch (ObjectDisposedException)
        {
            return;
        }

        try
        {
            if (IsDisposed)
            {
                return;
            }

            await action();
        }
        finally
        {
            try
            {
                PlaybackSemaphore.Release();
            }
            catch (ObjectDisposedException)
            {
                // サービス破棄と競合した場合は無視
            }
        }
    }

    /// <summary>
    /// 指定された音声再生要求に基づく再生処理の開始
    /// </summary>
    public Task PlayAsync(AudioPlayRequest request, int delayMs = 0) => RunLockedAsync(async () =>
    {
        try
        {
            // 再生準備状態のフラグをセット
            _isPreparing = true;

            // 表示タイトル等のメタ情報を補正した再生要求の保持
            CurrentRequest = request with
            {
                Title = string.IsNullOrEmpty(request.Title)
                    ? DefaultAudio.Title
                    : DisplayTextHelper.GetDisplayShortText(request.Title, 60)
            };
            Logger.LogInformation("音声再生を開始します。ID: {AudioId}, Title: {Title}", request.AudioId, CurrentRequest.Title);

            // 再生状態への遷移と現在再生中の音声情報の追跡サービスへの登録
            Deps.ActiveAudioTracker.SetActiveAudio(CurrentRequest);

            // 読み込み状態への遷移
            await UpdateState(() => { CurrentState = PlayerState.Loading; });

            // 待機時間が指定されている場合は間隔調整のために待機
            if (delayMs > 0)
            {
                await Task.Delay(delayMs);
            }

            // プレイヤー初期化処理の実行
            await InitializePlayerInternalAsync();

            // デコード用の一時WAVファイルの準備
            var tempWavPath = await Deps.WavTempManager.PrepareWavFileAsync(request.AudioId);

            // 再生準備状態のフラグをリセット
            _isPreparing = false;

            if (string.IsNullOrEmpty(tempWavPath))
            {
                Logger.LogError("再生用一時WAVファイルの準備に失敗しました。ID: {AudioId}", request.AudioId);
                await UpdateState(() => { CurrentState = PlayerState.Error; });
                return;
            }

            // 再生開始処理の実行
            await PlayInternalAsync(tempWavPath);

            // 設定に基づく再生速度の適用
            var settings = Deps.SettingsService.GetCurrentSettings();
            var rate = settings.ContentTasks.GetPlaybackRate(request.TaskType);

            await SetPlaybackRateInternalAsync(rate);
            await UpdateState(() => { CurrentPlaybackRate = rate; });

            // 各種変更イベントの発火と監視タイマーの作動
            await RaisePlayStartedAsync();
            PositionTimer.Start();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "音声再生処理中にエラーが発生しました。ID: {AudioId}", request.AudioId);
            await UpdateState(() => { CurrentState = PlayerState.Error; });
        }
    });

    /// <summary>
    /// 音声再生の一時停止処理
    /// </summary>
    public Task PauseAsync() => RunLockedAsync(async () =>
    {
        Logger.LogDebug("音声再生を一時停止します。ID: {AudioId}", CurrentAudioId);

        // 一時停止処理の実行および一時停止状態への遷移
        await PauseInternalAsync();
        await UpdateState(() => { CurrentState = PlayerState.Paused; });
    });

    /// <summary>
    /// 一時停止中である音声再生の再開処理
    /// </summary>
    public Task ResumeAsync() => RunLockedAsync(async () =>
    {
        Logger.LogDebug("音声再生を再開します。ID: {AudioId}", CurrentAudioId);

        // 再開処理の実行、再生状態への遷移および開始イベントの送出
        await ResumeInternalAsync();
        await UpdateState(() => { CurrentState = PlayerState.Playing; });
        await RaisePlayStartedAsync();
    });

    /// <summary>
    /// 音声再生の停止およびリソースの解放処理
    /// </summary>
    public Task StopAsync() => RunLockedAsync(async () =>
    {
        Logger.LogDebug("音声再生を停止します。ID: {AudioId}", CurrentAudioId);

        // 監視タイマーの停止および再生停止処理の実行
        PositionTimer.Stop();
        await StopInternalAsync();

        // トラッカーの登録を解除
        Deps.ActiveAudioTracker.SetActiveAudio(null);

        // 再生情報および状態の初期化、停止イベントの送出
        CurrentRequest = null;
        CurrentPosition = 0;
        Duration = 0;
        await UpdateState(() => { CurrentState = PlayerState.Idle; });
        await RaiseStoppedAsync();
    });

    /// <summary>
    /// 指定位置への再生位置の変更処理
    /// </summary>
    public Task SeekAsync(double position) => RunLockedAsync(async () =>
    {
        Logger.LogDebug("再生位置を変更します。位置: {Position}秒, ID: {AudioId}", position, CurrentAudioId);

        // シーク処理の実行と位置変更イベントの送出
        await SeekInternalAsync(position);
        CurrentPosition = position;
        await RaisePositionChangedAsync();
    });

    /// <summary>
    /// 再生速度の変更および適用処理
    /// </summary>
    public Task SetPlaybackRateAsync(double rate) => RunLockedAsync(async () =>
    {
        // 設定可能上限下限値による再生速度の補正
        var clamped = Math.Clamp(rate, AudioConstants.PlaybackLimit.MinRate, AudioConstants.PlaybackLimit.MaxRate);
        Logger.LogDebug("再生速度を設定します。倍率: {Rate}, ID: {AudioId}", clamped, CurrentAudioId);

        // 速度変更の適用および状態の更新
        await SetPlaybackRateInternalAsync(clamped);
        await UpdateState(() => { CurrentPlaybackRate = clamped; });
    });

    /// <summary>
    /// 再生位置を先頭に戻す処理
    /// </summary>
    public Task PreviousAsync()
    {
        // 先頭位置へのシーク処理の実行
        Logger.LogDebug("再生位置を先頭に戻します。ID: {AudioId}", CurrentAudioId);
        return SeekAsync(0);
    }

    /// <summary>
    /// 再生状態変更に伴う内部状態の更新とイベント通知処理
    /// </summary>
    protected virtual async Task NotifyStateChangedInternalAsync(PlayerState newState)
    {
        // 再生準備状態である場合は状態変更処理をスキップ
        if (_isPreparing)
        {
            return;
        }

        // 状態が変化している場合における更新処理の実行
        if (CurrentState != newState)
        {
            await UpdateState(() => { CurrentState = newState; });
        }
    }

    /// <summary>
    /// 総再生時間変更に伴う内部状態の更新処理
    /// </summary>
    protected async Task NotifyDurationChangedInternalAsync(double duration)
    {
        // 総再生時間の保持値の更新
        await UpdateState(() => { Duration = duration; });
    }

    /// <summary>
    /// 再生速度変更に伴う内部状態の更新処理
    /// </summary>
    protected async Task NotifyPlaybackRateChangedInternalAsync(double rate)
    {
        // 再生速度の保持値の更新
        await UpdateState(() => { CurrentPlaybackRate = rate; });
    }

    /// <summary>
    /// 音声再生完了に伴う状態リセットおよび自動連続再生のトリガー処理
    /// </summary>
    protected async Task HandlePlayEndedInternalAsync()
    {
        Logger.LogDebug("音声の再生が完了しました。ID: {AudioId}", CurrentAudioId);

        // 再生状態の一時停止、シーク位置のリセット
        await PauseAsync();
        await PreviousAsync();

        // 自動連続再生処理の開始
        var nextTrackPlayed = await TryPlayNextTrackAsync(CurrentRequest);

        // 次のトラックの再生が開始されなかった場合
        if (!nextTrackPlayed)
        {
            // 完了イベントの送出
            await RaisePlayEndedAsync();
        }
    }

    /// <summary>
    /// 同一履歴に紐づく次の有効な音声トラックの自動連続再生処理
    /// </summary>
    private async Task<bool> TryPlayNextTrackAsync(AudioPlayRequest? completedRequest)
    {
        if (completedRequest?.HistoryId is null || completedRequest.TaskType is null)
        {
            return false;
        }

        var currentType = completedRequest.TaskType.Value;
        var id = completedRequest.HistoryId.Value;

        try
        {
            // 後続の有効な再生要求情報の検索
            var nextRequest = await Deps.AudioPlaybackDbService.GetNextPlaybackRequestAsync(
                id,
                currentType,
                completedRequest.Page);

            if (nextRequest is not null)
            {
                Logger.LogInformation("自動連続再生: 次の音声を再生します。TaskType: {Type}", nextRequest.TaskType);

                // 非同期再生タスクの切り離し実行
                _ = Task.Run(() => PlayAsync(nextRequest, delayMs: 1000));
                return true;
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "自動連続再生の移行処理中にエラーが発生しました。");
        }

        return false;
    }

    /// <summary>
    /// 再生中のエラー発生に伴うクリーンアップおよびエラー状態への遷移処理
    /// </summary>
    protected async Task HandlePlayerErrorAsync(Exception? ex)
    {
        Logger.LogError(ex, "再生中にエラーが発生しました。ID: {AudioId}", CurrentAudioId);

        // 監視タイマーの停止
        PositionTimer.Stop();

        // エラー状態への遷移処理
        await UpdateState(() => { CurrentState = PlayerState.Error; });
    }

    /// <summary>
    /// 再生状態の更新と変更イベントの送出
    /// </summary>
    protected async Task UpdateState(Action action)
    {
        // 状態更新処理の実行
        action();
        UpdateKeepScreenOnState(CurrentState);
        await RaiseStateChangedAsync();
    }

    /// <summary>
    /// 再生状態に応じた画面表示状態の更新処理
    /// </summary>
    private void UpdateKeepScreenOnState(PlayerState state)
    {
        try
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (DeviceDisplay.Current is not null)
                {
                    bool shouldKeepOn = state == PlayerState.Playing;

                    if (DeviceDisplay.Current.KeepScreenOn != shouldKeepOn)
                    {
                        // 画面表示状態の更新
                        DeviceDisplay.Current.KeepScreenOn = shouldKeepOn;
                        Logger.LogDebug("音声再生状態 {State} に伴い、KeepScreenOn を {Value} に更新しました。", state, shouldKeepOn);
                    }
                }
            });
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "画面表示状態の更新中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// 状態変更イベントの送出処理
    /// </summary>
    protected async Task RaiseStateChangedAsync() => await OnStateChanged.InvokeEventSafelyAsync();

    /// <summary>
    /// 再生開始イベントの送出処理
    /// </summary>
    protected async Task RaisePlayStartedAsync() => await OnPlayStarted.InvokeEventSafelyAsync();

    /// <summary>
    /// 再生停止イベントの送出処理
    /// </summary>
    protected async Task RaiseStoppedAsync() => await OnStopped.InvokeEventSafelyAsync();

    /// <summary>
    /// 再生完了イベントの送出処理
    /// </summary>
    protected async Task RaisePlayEndedAsync() => await OnPlayEnded.InvokeEventSafelyAsync();

    /// <summary>
    /// 再生位置変更イベントの送出処理
    /// </summary>
    protected async Task RaisePositionChangedAsync() => await OnPositionChanged.InvokeEventSafelyAsync();

    /// <summary>
    /// プラットフォーム固有の再生プレイヤー初期化処理
    /// </summary>
    protected abstract Task InitializePlayerInternalAsync();

    /// <summary>
    /// プラットフォーム固有の音声再生開始処理
    /// </summary>
    protected abstract Task PlayInternalAsync(string wavPath);

    /// <summary>
    /// プラットフォーム固有の一時停止処理
    /// </summary>
    protected abstract Task PauseInternalAsync();

    /// <summary>
    /// プラットフォーム固有の再生再開処理
    /// </summary>
    protected abstract Task ResumeInternalAsync();

    /// <summary>
    /// プラットフォーム固有の再生停止処理
    /// </summary>
    protected abstract Task StopInternalAsync();

    /// <summary>
    /// プラットフォーム固有のシーク処理
    /// </summary>
    protected abstract Task SeekInternalAsync(double position);

    /// <summary>
    /// プラットフォーム固有の再生速度適用処理
    /// </summary>
    protected abstract Task SetPlaybackRateInternalAsync(double rate);

    /// <summary>
    /// プラットフォーム固有の再生位置監視タイマー経過時の処理
    /// </summary>
    protected abstract Task OnPositionTimerElapsedAsync();

    /// <summary>
    /// 再生位置監視タイマーの再入防止フラグ（0: 待機中, 1: 実行中）
    /// </summary>
    private int _isPositionTimerRunning;

    /// <summary>
    /// 再生位置監視タイマーイベントの内部ハンドリング処理
    /// </summary>
    private async void OnPositionTimerElapsedInternal(object? sender, ElapsedEventArgs e)
    {
        // リソース破棄状態および多重実行の判定
        if (IsDisposed || Interlocked.Exchange(ref _isPositionTimerRunning, 1) != 0)
        {
            return;
        }

        try
        {
            // 固有監視処理の実行
            await OnPositionTimerElapsedAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                Logger.LogWarning(ex, "再生位置監視タイマーの処理中にエラーが発生しました。");
            }
        }
        finally
        {
            Interlocked.Exchange(ref _isPositionTimerRunning, 0);
        }
    }

    /// <summary>
    /// 派生クラス固有の管理リソース解放処理（排他制御された破棄フロー内から一度だけ呼ばれる）
    /// </summary>
    protected virtual void DisposeManagedResources()
    {
    }

    /// <summary>
    /// クラスで使用された管理リソースおよび非管理リソースの解放処理
    /// </summary>
    protected virtual void Dispose(bool disposing)
    {
        // 二重破棄の防止判定
        if (Interlocked.Exchange(ref _isDisposed, 1) != 0)
        {
            return;
        }

        // 管理対象リソースの破棄
        if (disposing)
        {
            PositionTimer.Elapsed -= OnPositionTimerElapsedInternal;
            PositionTimer.Stop();
            PositionTimer.Dispose();
            DisposeManagedResources();
            PlaybackSemaphore.Dispose();
        }
    }

    /// <summary>
    /// 外部から呼び出されるリソース破棄処理
    /// </summary>
    public void Dispose()
    {
        // オブジェクトの破棄およびガベージコレクションへの抑制処理
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}
