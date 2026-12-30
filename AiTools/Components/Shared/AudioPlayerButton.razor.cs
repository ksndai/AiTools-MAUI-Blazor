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
    /// 現在オーディオサービスが扱っているトラックが、このボタンの対象トラックかどうかを判定します。
    /// </summary>
    private bool IsThisTrackActive => AudioPlaybackService.CurrentAudioId == Request?.AudioId;

    /// <summary>
    /// このボタンの対象トラックが、現在オーディオサービスによって読み込み中かどうかを判定します。
    /// </summary>
    private bool IsThisTrackLoading => IsThisTrackActive && AudioPlaybackService.CurrentState == PlayerState.Loading;

    /// <summary>
    /// このボタンの対象トラックのファイルパスを取得します。
    /// </summary>
    private string? FilePath => AudioPathHelper.FindAudioPath(Request?.AudioId);

    protected override void OnInitialized()
    {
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

        if (IsThisTrackActive)
        {
            switch (AudioPlaybackService.CurrentState)
            {
                case PlayerState.Playing:
                    await AudioPlaybackService.PauseAsync();
                    break;

                case PlayerState.Paused:
                    await AudioPlaybackService.ResumeAsync();
                    break;

                case PlayerState.Idle:
                    await AudioPlaybackService.PlayAsync(Request);
                    break;
            }
        }
        else
        {
            await AudioPlaybackService.PlayAsync(Request);
        }
    }

    /// <summary>
    /// 現在の再生状態に応じて、適切なボタンアイコンを返します。
    /// </summary>
    private string GetButtonIcon()
    {
        return IsThisTrackActive && AudioPlaybackService.CurrentState == PlayerState.Playing
            ? Icons.Material.Filled.Pause
            : Icons.Material.Filled.PlayArrow;
    }

    /// <summary>
    /// オーディオサービスの状態変更を検知し、UIを再描画します。
    /// </summary>
    private async Task OnAudioPlaybackServiceStateChanged() => await InvokeAsync(StateHasChanged);

    public void Dispose()
    {
        AudioPlaybackService.OnStateChanged -= OnAudioPlaybackServiceStateChanged;
        GC.SuppressFinalize(this);
    }
}
