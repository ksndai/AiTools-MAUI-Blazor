namespace AiTools.Components.Shared;

/// <summary>
/// 音声再生プレイヤーのフローティング表示管理
/// </summary>
public partial class FloatingAudioPlayer
{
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
    private bool Disabled =>
        AudioPlaybackService.CurrentState == PlayerState.Error || ActiveAudioTracker.CurrentAudioId is null;

    /// <summary>
    /// 画面表示用の再生位置
    /// </summary>
    private double _displayPosition;

    /// <summary>
    /// コンポーネントの初期化処理
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        // 基本クラスの初期化
        await base.OnInitializedAsync();

        // 各種サービスからのイベント購読設定
        AudioPlaybackService.OnStateChanged += OnStateChanged;
        AudioPlaybackService.OnPositionChanged += OnStateChanged;
        AudioPlaybackService.OnPlayStarted += OnPlayStarted;
        AudioPlaybackService.OnPlayEnded += OnPlayEnded;
        AudioPlaybackService.OnStopped += OnPlayEnded;
        FabManagerService.OnChange += OnStateChanged;

        // 初期再生位置の同期
        _displayPosition = AudioPlaybackService.CurrentPosition;
    }

    /// <summary>
    /// インスタンスの破棄処理
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        // イベント購読の解除
        AudioPlaybackService.OnStateChanged -= OnStateChanged;
        AudioPlaybackService.OnPositionChanged -= OnStateChanged;
        AudioPlaybackService.OnPlayStarted -= OnPlayStarted;
        AudioPlaybackService.OnPlayEnded -= OnPlayEnded;
        AudioPlaybackService.OnStopped -= OnPlayEnded;
        FabManagerService.OnChange -= OnStateChanged;

        // 基本クラスの破棄およびリソース解放
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// 再生状態および位置の変更通知に伴う画面更新処理
    /// </summary>
    private async Task OnStateChanged()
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
    /// 再生開始時の表示制御処理
    /// </summary>
    private async Task OnPlayStarted()
    {
        // プレイヤーの表示状態の有効化
        if (!FabManagerService.IsPlayerVisible)
        {
            await FabManagerService.SetPlayerVisibleAsync(true);
        }
    }

    /// <summary>
    /// 再生終了または停止時の非表示制御処理
    /// </summary>
    private async Task OnPlayEnded()
    {
        // プレイヤーの表示状態の無効化
        if (FabManagerService.IsPlayerVisible)
        {
            await FabManagerService.SetPlayerVisibleAsync(false);
        }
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
        var request = ActiveAudioTracker.CurrentRequest;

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