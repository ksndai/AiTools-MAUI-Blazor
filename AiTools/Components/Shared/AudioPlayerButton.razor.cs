namespace AiTools.Components.Shared;

public partial class AudioPlayerButton
{
    /// <summary>
    /// 再生リクエスト
    /// </summary>
    [Parameter] public AudioPlayRequest? Request { get; set; }

    /// <summary>
    /// ボタンに適用するカスタムCSSスタイル。
    /// </summary>
    [Parameter] public string Style { get; set; } = "";

    /// <summary>
    /// ボタンに適用するカスタムCSSスタイル。
    /// </summary>
    [Parameter] public string Class { get; set; } = "";

    /// <summary>
    /// ボタンの活性状態を示すフラグ
    /// </summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>
    /// 内部プレイヤーで再生するか
    /// </summary>
    private bool IsInternalPlayer => SettingsService.IsInternalPlayer;

    /// <summary>
    /// 現在オーディオサービスが扱っているトラックが、このボタンの対象トラックかどうかを判定します。
    /// </summary>
    private bool IsThisTrackActive => ActiveAudioTracker.CurrentAudioId == Request?.AudioId;

    /// <summary>
    /// このボタンの対象トラックが、現在オーディオサービスによって読み込み中かどうかを判定します。
    /// </summary>
    private bool IsThisTrackLoading => IsThisTrackActive && AudioPlaybackService.CurrentState == PlayerState.Loading;

    /// <summary>
    /// このボタンの対象トラックのファイルパスを取得します。
    /// </summary>
    private string? FilePath => AudioPathHelper.FindPlayablePath(Request?.AudioId);

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        // サービスの再生状態が変化したら、UIを更新するためにイベントを購読します。
        AudioPlaybackService.OnStateChanged += OnAudioPlaybackServiceStateChanged;
    }

    /// <summary>
    /// ボタンがクリックされたときのメインの処理。
    /// サービスの状態に応じて、再生/一時停止/再開を切り替えます。
    /// </summary>
    private async Task HandleClick()
    {
        if (Request is null)
        {
            return;
        }

        if (FilePath is null)
        {
            Snackbar.Add("再生元の音声ファイルが見つかりません。", Severity.Error);
            return;
        }

        if (IsInternalPlayer)
        {
            if (IsThisTrackActive)
            {
                switch (AudioPlaybackService.CurrentState)
                {
                    case PlayerState.Playing:
                        // 再生中なら一時停止
                        await AudioPlaybackService.PauseAsync();
                        break;

                    case PlayerState.Paused:
                        // 一時停止中、は再生を再開
                        await AudioPlaybackService.ResumeAsync();
                        break;

                    case PlayerState.Idle:
                    case PlayerState.Error:
                        await AudioPlaybackService.PlayAsync(Request);
                        break;
                }
            }
            else
            {
                await AudioPlaybackService.PlayAsync(Request);
            }
        }
        else
        {
            await Logic.OpenFileAsync(FilePath);
        }
    }

    /// <summary>
    /// 現在の再生状態に応じて、適切なボタンアイコンを返します。
    /// </summary>
    private string GetButtonIcon()
    {
        if (!IsThisTrackActive) return Icons.Material.Filled.PlayArrow; // 非アクティブ時は常に再生アイコン

        return AudioPlaybackService.CurrentState switch
        {
            PlayerState.Playing => Icons.Material.Filled.Pause,      // 再生中 -> 一時停止アイコン
            PlayerState.Error => Icons.Material.Filled.Replay,     // エラー -> 再試行アイコン
            _ => Icons.Material.Filled.PlayArrow,  // 上記以外 (Paused, Finished, Idleなど) -> 再生アイコン
        };
    }

    /// <summary>
    /// 現在の再生状態に応じて、ボタンの色を決定します。
    /// </summary>
    private Color GetButtonColor()
    {
        // エラー発生時のみボタンの色をErrorにする
        return IsThisTrackActive && AudioPlaybackService.CurrentState == PlayerState.Error
            ? Color.Error
            : Color.Primary;
    }

    /// <summary>
    /// オーディオサービスの状態変更を検知し、UIを再描画します。
    /// </summary>
    private async Task OnAudioPlaybackServiceStateChanged() => await InvokeAsync(StateHasChanged);

    /// <summary>
    /// コンポーネントが破棄される際に、イベントハンドラの購読を解除します。
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        AudioPlaybackService.OnStateChanged -= OnAudioPlaybackServiceStateChanged;
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}
