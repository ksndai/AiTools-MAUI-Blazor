namespace AiTools.Components.Pages;

/// <summary>
/// 音声合成ページのUI制御および状態管理クラス
/// </summary>
public partial class SpeechPage
{
    private const string Placeholder = """
        ■ 対話モード使用方法
        [話者: テキスト]の形式で入力してください。話者が変わる際には改行を入れてください。
        2人まで対応しています。最初の話者に女性、2番目の話者に男性のボイスが使用されます。

        例:
        SpeakerA: こんにちは。
        SpeakerB: こんばんは。
        """;

    [Parameter, SupplyParameterFromQuery(Name = QueryKeys.Id)]
    public Guid? Id { get; set; }

    private WorkflowSubscription? _workflowSub;

    private SpeechPageState state = new();

    private Guid? AudioId => state.GetAudioId();

    private bool IsProcessing =>
        WorkflowManagerService.IsWorkflowRunning(new WorkflowKey(state.Id, TaskType.SpeechAudio, AppPage.Speech));

    protected override void OnInitialized()
    {
        _workflowSub = new(
            WorkflowManagerService,
            onRunning: () => InvokeAsync(StateHasChanged),
            onData: OnWorkflowDataUpdatedAsync);
    }

    public void Dispose()
    {
        _workflowSub?.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task OnWorkflowDataUpdatedAsync(Guid updatedId)
    {
        if (state.Id != updatedId)
        {
            return;
        }

        var history = await HistoryService.GetHistoryByIdAsync(updatedId);
        if (history is not null && history.Page == AppPage.Speech)
        {
            var latest = SpeechPageStateExtensions.CreateFromHistory(history);
            // 対話モードはDB非永続のため、更新同期時は画面上の選択状態を維持
            latest.IsMultiSpeaker = state.IsMultiSpeaker;
            state = latest;
            await InvokeAsync(StateHasChanged);
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        // ページ遷移中の不正な実行防止
        if (!Logic.IsOnPage(AppPage.Speech))
        {
            return;
        }

        if (Id.HasValue)
        {
            var history = await HistoryService.GetHistoryByIdAsync(Id.Value);
            if (history is not null && history.Page == AppPage.Speech)
            {
                state = SpeechPageStateExtensions.CreateFromHistory(history);
            }
        }
        else
        {
            CreateNewSpeech();
        }
    }

    /// <summary>
    /// 新規の音声作成画面を開く
    /// </summary>
    private void CreateNewSpeech()
    {
        state = new SpeechPageState();
        Logic.NavigateTo(AppPage.Speech, new(state.Id, ReplaceHistory: true));
    }

    /// <summary>
    /// 現在の履歴削除完了時の画面遷移処理
    /// </summary>
    private void OnCurrentDeletedAsync()
    {
        CreateNewSpeech();
    }

    /// <summary>
    /// テキスト変更時の状態更新および音声キャッシュクリア処理
    /// </summary>
    private async Task OnSpeechTextChanged(string newText)
    {
        state.SpeechText = newText;
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// クリップボードからのデータ取得
    /// </summary>
    private async Task PasteFromClipboard()
    {
        await Logic.PasteFromClipboardAsync(OnSpeechTextChanged);
    }

    /// <summary>
    /// テキストクリア
    /// </summary>
    private async Task ClearTextAsync()
    {
        await OnSpeechTextChanged(string.Empty);
    }

    /// <summary>
    /// 音声ファイルのローカル保存
    /// </summary>
    private async Task DownloadAudioAsync()
    {
        var id = state.GetAudioId();
        if (id is null)
        {
            return;
        }
        await Logic.DownloadAudioAsync(id.Value, state.GetDisplayName());
    }
}