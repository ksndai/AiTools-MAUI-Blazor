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
    /// 再生処理排他制御用セマフォ
    /// </summary>
    protected readonly SemaphoreSlim PlaybackSemaphore = new(1, 1);

    /// <summary>
    /// 再生位置監視用タイマー
    /// </summary>
    private readonly System.Timers.Timer _positionTimer;

    private readonly Lock _stateLock = new();
    private bool _isDisposed;
    private bool _isPositionTimerRunning;

    /// <summary>
    /// リソース破棄状態
    /// </summary>
    protected bool IsDisposed
    {
        get
        {
            lock (_stateLock)
            {
                return _isDisposed;
            }
        }
    }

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
    public Guid? CurrentAudioId => CurrentRequest?.AudioId;

    /// <summary>
    /// 現在の音声再生要求情報
    /// </summary>
    public AudioPlayRequest? CurrentRequest { get; protected set; }

    /// <summary>
    /// 再生状態変化時の非同期イベント
    /// </summary>
    public event Func<Task>? OnStateChanged;

    /// <summary>
    /// 再生位置変更時の非同期イベント
    /// </summary>
    public event Func<Task>? OnPositionChanged;

    private bool _isPreparing;

    private bool IsPreparing
    {
        get
        {
            lock (_stateLock)
            {
                return _isPreparing;
            }
        }
        set
        {
            lock (_stateLock)
            {
                _isPreparing = value;
            }
        }
    }

    /// <summary>
    /// コンストラクタによる各依存サービスと再生位置監視タイマーの初期化処理
    /// </summary>
    protected AudioPlaybackServiceBase(AudioPlaybackDependencies deps)
    {
        Deps = deps;

        // 再生位置監視タイマーの生成とイベントの購読
        _positionTimer = new System.Timers.Timer(500);
        _positionTimer.Elapsed += OnPositionTimerElapsedInternal;
    }

    /// <summary>
    /// プレイヤーの初期化処理
    /// </summary>
    public Task InitializePlayerAsync() => RunLockedAsync(InitializePlayerInternalAsync);

    /// <summary>
    /// セマフォによる排他制御下で非同期処理を実行
    /// </summary>
    private async Task RunLockedAsync(Func<Task> action)
    {
        if (IsDisposed)
        {
            return;
        }

        await PlaybackSemaphore.WaitAsync();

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
            PlaybackSemaphore.Release();
        }
    }

    /// <summary>
    /// 指定された音声再生要求に基づく再生処理の開始
    /// </summary>
    public Task PlayAsync(AudioPlayRequest request) => RunLockedAsync(async () =>
    {
        try
        {
            string? audioPath;

            // 例外発生時も必ず解除する
            IsPreparing = true;
            try
            {
                // 表示タイトル等のメタ情報を補正した再生要求の保持
                var normalizedRequest = request with
                {
                    Title = string.IsNullOrEmpty(request.Title)
                        ? DefaultAudio.Title
                        : DisplayTextHelper.GetDisplayShortText(request.Title, 60)
                };
                CurrentRequest = normalizedRequest;
                AppLog.Information($"音声再生を開始します。ID: {request.AudioId}, Title: {normalizedRequest.Title}");

                // 読み込み状態への遷移（タイトル更新に伴うUI再描画も兼ねる）
                await SetStateAsync(PlayerState.Loading, forceNotify: true);

                // プレイヤー初期化処理の実行
                await InitializePlayerInternalAsync();

                audioPath = AudioPathHelper.FindAudioPath(request.AudioId);
            }
            finally
            {
                IsPreparing = false;
            }

            if (IsDisposed)
            {
                return;
            }

            if (string.IsNullOrEmpty(audioPath))
            {
                AppLog.Error($"再生対象の音声ファイルが見つかりません。ID: {request.AudioId}");
                await StopCoreAsync();
                return;
            }

            // 再生開始処理の実行
            await PlayInternalAsync(audioPath);

            // 設定に基づく再生速度の適用
            var settings = Deps.SettingsService.GetCurrentSettings();
            var rate = settings.ContentTasks.GetPlaybackRate(request.TaskType);

            await SetPlaybackRateInternalAsync(rate);
            CurrentPlaybackRate = rate;
            await RaiseStateChangedAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                AppLog.Error(ex, $"音声再生処理中にエラーが発生しました。ID: {request.AudioId}");
                await ResetToIdleSafelyAsync();
            }
        }
    });

    /// <summary>
    /// 音声再生の一時停止処理
    /// </summary>
    public Task PauseAsync() => RunLockedAsync(async () =>
    {
        AppLog.Debug($"音声再生を一時停止します。ID: {CurrentAudioId}");

        // 一時停止処理の実行および一時停止状態への遷移
        await PauseInternalAsync();
        await SetStateAsync(PlayerState.Paused);
    });

    /// <summary>
    /// 一時停止中である音声再生の再開処理
    /// </summary>
    public Task ResumeAsync() => RunLockedAsync(async () =>
    {
        AppLog.Debug($"音声再生を再開します。ID: {CurrentAudioId}");

        // 再開処理の実行および再生状態への遷移
        await ResumeInternalAsync();
        await SetStateAsync(PlayerState.Playing);
    });

    /// <summary>
    /// 音声再生の停止およびリソースの解放処理
    /// </summary>
    public Task StopAsync() => RunLockedAsync(StopCoreAsync);

    /// <summary>
    /// 指定IDに関連する再生中音声の停止処理
    /// </summary>
    public async Task StopIfActiveAsync(Guid id)
    {
        if (!IsMatchingRequest(CurrentRequest, id))
        {
            return;
        }

        try
        {
            await RunLockedAsync(async () =>
            {
                var currentRequest = CurrentRequest;
                if (!IsMatchingRequest(currentRequest, id))
                {
                    return;
                }

                AppLog.Information(
                    $"削除対象のID ({id}) が現在再生中の音声 (AudioId: {currentRequest!.AudioId}) と関連しているため、再生を停止します。");

                await StopCoreAsync();
            });
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "削除に伴う音声再生の停止処理中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// 指定IDが再生要求（AudioIdまたはHistoryId）と一致するか判定する
    /// </summary>
    private static bool IsMatchingRequest(AudioPlayRequest? request, Guid id) =>
        request is not null && (request.AudioId == id || request.HistoryId == id);

    /// <summary>
    /// 排他制御下で実行する音声再生の停止およびリソース解放の本体処理
    /// </summary>
    private async Task StopCoreAsync()
    {
        AppLog.Debug($"音声再生を停止します。ID: {CurrentAudioId}");

        // 再生停止処理の実行
        await StopInternalAsync();

        // 再生情報および状態の初期化
        CurrentRequest = null;
        CurrentPosition = 0;
        Duration = 0;
        await SetStateAsync(PlayerState.Idle, forceNotify: true);
    }

    /// <summary>
    /// エラー発生時に安全に停止状態へ復帰する処理
    /// </summary>
    private async Task ResetToIdleSafelyAsync()
    {
        try
        {
            await StopCoreAsync();
        }
        catch (Exception ex)
        {
            AppLog.Warning(ex, "エラー時の再生停止処理中に追加エラーが発生しました。");
            CurrentRequest = null;
            CurrentPosition = 0;
            Duration = 0;
            await SetStateAsync(PlayerState.Idle, forceNotify: true);
        }
    }

    /// <summary>
    /// 指定位置への再生位置の変更処理
    /// </summary>
    public Task SeekAsync(double position) => RunLockedAsync(async () =>
    {
        AppLog.Debug($"再生位置を変更します。位置: {position}秒, ID: {CurrentAudioId}");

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
        AppLog.Debug($"再生速度を設定します。倍率: {clamped}, ID: {CurrentAudioId}");

        // 速度変更の適用および状態の更新
        await SetPlaybackRateInternalAsync(clamped);
        CurrentPlaybackRate = clamped;
        await RaiseStateChangedAsync();
    });

    /// <summary>
    /// 再生位置を先頭に戻す処理
    /// </summary>
    public Task PreviousAsync()
    {
        // 先頭位置へのシーク処理の実行
        AppLog.Debug($"再生位置を先頭に戻します。ID: {CurrentAudioId}");
        return SeekAsync(0);
    }

    /// <summary>
    /// 再生状態変更に伴う内部状態の更新とイベント通知処理
    /// </summary>
    protected async Task NotifyStateChangedInternalAsync(PlayerState newState)
    {
        if (IsPreparing)
        {
            return;
        }

        await SetStateAsync(newState);
    }

    /// <summary>
    /// 総再生時間変更に伴う内部状態の更新処理
    /// </summary>
    protected async Task NotifyDurationChangedInternalAsync(double duration)
    {
        if (Math.Abs(Duration - duration) <= 0.001)
        {
            return;
        }

        Duration = duration;
        await RaiseStateChangedAsync();
    }

    /// <summary>
    /// 音声再生完了に伴う停止処理および完了通知の送出
    /// </summary>
    protected async Task HandlePlayEndedInternalAsync()
    {
        // 新規トラックの準備中に発生した旧トラックの完了イベントは無視する
        if (IsPreparing)
        {
            return;
        }

        var endedAudioId = CurrentAudioId;
        if (endedAudioId is null)
        {
            return;
        }

        AudioPlayRequest? completedRequest = null;

        await RunLockedAsync(async () =>
        {
            if (CurrentRequest is null || CurrentAudioId != endedAudioId)
            {
                return;
            }

            completedRequest = CurrentRequest;
            AppLog.Debug($"音声の再生が完了しました。ID: {completedRequest.AudioId}");

            await StopCoreAsync();
        });

        if (completedRequest is not null && !IsDisposed)
        {
            await NotifyPlayCompletedAsync(completedRequest);
        }
    }

    /// <summary>
    /// 再生完了のローカル通知を送信（タップで関連ページへ遷移可能）
    /// </summary>
    private async Task NotifyPlayCompletedAsync(AudioPlayRequest completedRequest)
    {
        try
        {
            var payload = completedRequest.Page is not null
                ? JsonSerializer.Serialize(new NavigationPayload(completedRequest.Page.Value, completedRequest.HistoryId))
                : null;

            await Deps.LocalNotificationService.ShowNowAsync(
                "再生完了",
                completedRequest.Title,
                NotificationIds.AudioPlaybackCompletedId,
                new NotificationOptions
                {
                    IconType = NotificationIconType.Default,
                    Payload = payload
                });
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, $"再生完了通知の送信に失敗しました。ID: {completedRequest.AudioId}");
        }
    }

    /// <summary>
    /// 再生中のエラー発生に伴うクリーンアップおよび停止状態への復帰処理
    /// </summary>
    protected async Task HandlePlayerErrorAsync(Exception? ex)
    {
        AppLog.Error(ex, $"再生中にエラーが発生しました。ID: {CurrentAudioId}");
        await RunLockedAsync(ResetToIdleSafelyAsync);
    }

    /// <summary>
    /// 再生状態の更新と副作用（画面常時点灯・監視タイマー・通知）の適用
    /// </summary>
    protected async Task SetStateAsync(PlayerState newState, bool forceNotify = false)
    {
        if (CurrentState == newState)
        {
            if (forceNotify)
            {
                await RaiseStateChangedAsync();
            }
            return;
        }

        CurrentState = newState;
        UpdateKeepScreenOnState(newState);

        lock (_stateLock)
        {
            if (!_isDisposed)
            {
                if (newState == PlayerState.Playing)
                {
                    _positionTimer.Start();
                }
                else
                {
                    _positionTimer.Stop();
                }
            }
        }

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
                        AppLog.Debug($"音声再生状態 {state} に伴い、KeepScreenOn を {shouldKeepOn} に更新しました。");
                    }
                }
            });
        }
        catch (Exception ex)
        {
            AppLog.Warning(ex, "画面表示状態の更新中にエラーが発生しました。");
        }
    }

    /// <summary>
    /// 状態変更イベントの送出処理
    /// </summary>
    protected async Task RaiseStateChangedAsync() => await OnStateChanged.InvokeEventSafelyAsync();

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
    protected abstract Task PlayInternalAsync(string audioPath);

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
    /// 再生位置監視タイマーイベントの内部ハンドリング処理
    /// </summary>
    private async void OnPositionTimerElapsedInternal(object? sender, ElapsedEventArgs e)
    {
        lock (_stateLock)
        {
            if (_isDisposed || CurrentState != PlayerState.Playing || _isPositionTimerRunning)
            {
                return;
            }

            _isPositionTimerRunning = true;
        }

        try
        {
            await OnPositionTimerElapsedAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                AppLog.Warning(ex, "再生位置監視タイマーの処理中にエラーが発生しました。");
            }
        }
        finally
        {
            lock (_stateLock)
            {
                _isPositionTimerRunning = false;
            }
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
        lock (_stateLock)
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;

            if (disposing)
            {
                _positionTimer.Elapsed -= OnPositionTimerElapsedInternal;
                _positionTimer.Stop();
                _positionTimer.Dispose();
            }
        }

        // 派生側の破棄処理から IsDisposed が参照されてもデッドロックしないようロック外で実行
        if (disposing)
        {
            DisposeManagedResources();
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
