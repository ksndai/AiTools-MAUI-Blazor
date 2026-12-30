namespace AiTools.Components.Shared;

/// <summary>
/// 音声再生プレイヤーのフローティング表示管理
/// </summary>
public partial class FloatingAudioPlayer
{
    [Parameter] public bool IsVisible { get; set; }
    [Parameter] public EventCallback<bool> IsVisibleChanged { get; set; }

    /// <summary>
    /// 重なり順の制御値
    /// </summary>
    private static int ZIndex => LayoutConstants.FloatingAudioPlayerZIndex;

    /// <summary>
    /// プレイヤーの高さ設定
    /// </summary>
    private static int Height => LayoutConstants.FloatingAudioPlayerHeight;

    /// <summary>
    /// 操作無効状態の判定
    /// </summary>
    private bool Disabled => AudioPlaybackService.CurrentAudioId is null;

    /// <summary>
    /// 画面表示用の再生位置
    /// </summary>
    private double _displayPosition;

    /// <summary>
    /// 前回通知時の再生状態（プレイヤー表示・非表示の自動切替判定用）
    /// </summary>
    private PlayerState _lastPlayerState;

    /// <summary>
    /// 前回通知時の再生オーディオID
    /// </summary>
    private Guid? _lastAudioId;

    /// <summary>
    /// コンポーネントの初期化処理
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        // 基本クラスの初期化
        await base.OnInitializedAsync();

        // 初期状態の同期
        _lastPlayerState = AudioPlaybackService.CurrentState;
        _lastAudioId = AudioPlaybackService.CurrentAudioId;
        _displayPosition = AudioPlaybackService.CurrentPosition;

        // 各種サービスからのイベント購読設定
        AudioPlaybackService.OnStateChanged += OnPlaybackStateChanged;
        AudioPlaybackService.OnPositionChanged += UpdateDisplayAsync;
    }

    public void Dispose()
    {
        AudioPlaybackService.OnStateChanged -= OnPlaybackStateChanged;
        AudioPlaybackService.OnPositionChanged -= UpdateDisplayAsync;
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// 再生状態の変更通知に伴う表示制御および画面更新処理
    /// </summary>
    private async Task OnPlaybackStateChanged()
    {
        var currentState = AudioPlaybackService.CurrentState;
        var currentAudioId = AudioPlaybackService.CurrentAudioId;

        var becamePlaying = currentState == PlayerState.Playing
            && (_lastPlayerState != PlayerState.Playing || currentAudioId != _lastAudioId);
        var becameIdle = currentState == PlayerState.Idle
            && _lastPlayerState != PlayerState.Idle;

        _lastPlayerState = currentState;
        _lastAudioId = currentAudioId;

        if (becamePlaying && !IsVisible)
        {
            // OSメディアコールバック等バックグラウンドスレッドからの通知に備えDispatcher経由で実行
            await InvokeAsync(() => IsVisibleChanged.InvokeAsync(true));
        }
        else if (becameIdle && IsVisible)
        {
            await InvokeAsync(() => IsVisibleChanged.InvokeAsync(false));
        }

        await UpdateDisplayAsync();
    }

    /// <summary>
    /// 再生位置およびUI表示状態の更新処理
    /// </summary>
    private async Task UpdateDisplayAsync()
    {
        _displayPosition = AudioPlaybackService.CurrentPosition;
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// シークバー操作確定時の再生位置変更処理
    /// </summary>
    private async Task OnSeekAsync(double value)
    {
        // 位置の更新
        _displayPosition = value;

        // 再生エンジンへのシーク要求
        await AudioPlaybackService.SeekAsync(value);
    }

    /// <summary>
    /// 再生速度の初期化処理
    /// </summary>
    private async Task SetDefaultPlaybackRate()
    {
        // 有効な再生対象が存在する場合のみ標準速度に設定
        if (!Disabled)
        {
            await AudioPlaybackService.SetPlaybackRateAsync(1.0);
        }
    }

    /// <summary>
    /// 再生位置の先頭戻し
    /// </summary>
    private async Task PreviousAsync()
    {
        // 有効な再生対象が存在する場合のみ
        if (!Disabled)
        {
            await AudioPlaybackService.PreviousAsync();
        }
    }

    /// <summary>
    /// 再生時間の書式化処理
    /// </summary>
    private static string FormatTime(double seconds)
    {
        // 不正な値の補正
        if (double.IsNaN(seconds) || seconds < 0)
        {
            seconds = 0;
        }

        // 時刻文字列への変換
        return TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss");
    }

    /// <summary>
    /// 関連ページへの画面遷移処理
    /// </summary>
    private void NavigateToAssociatedPage()
    {
        var request = AudioPlaybackService.CurrentRequest;

        if (request is null ||
            request.Page is null)
        {
            return;
        }

        // 識別情報の有無に応じた遷移処理の実行
        if (request.HistoryId is not null)
        {
            Logic.NavigateTo(request.Page.Value, new(request.HistoryId.Value));
        }
        else
        {
            Logic.NavigateTo(request.Page.Value);
        }
    }
}